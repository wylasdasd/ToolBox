using DynamicData;
using MathNet.Numerics;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SkiaSharp;
using SkiaSharp.Views.Blazor;
using System.Net.Http;
using System.Timers;

namespace WebBlazor.Client.Compoents
{
    public partial class SkiaInput : ComponentBase
    {
        [Inject] private HttpClient Http { get; set; } = default!;
        [Inject] private NavigationManager Navigation { get; set; } = default!;

        private SKCanvasView canvasView;

        private float width = 400;
        private float height = 400;
        private string canvasStyle;

        // 缩放因子：每个单位长度代表的像素数
        private float _digitalUnitX = 50f;

        public float DigitalUnitX
        {
            get => _digitalUnitX;
            set
            {
                if (value > 0) // 确保缩放因子为正
                {
                    _digitalUnitX = value;
                }
            }
        }

        private float _digitalUnitY = 50f;

        public float DigitalUnitY
        {
            get => _digitalUnitY;
            set
            {
                if (value > 0) // 确保缩放因子为正
                {
                    _digitalUnitY = value;
                }
            }
        }

        private float tickSpacingX = 50; // X轴刻度间距
        private float tickSpacingY = 50; // Y轴刻度间距

        // 零点实际映射
        private SKPoint originScreenCoords;

        private bool modifyCenterPoint = false;

        private float centerX = 0;
        private float centerY = 0;
        private SKPath? path;
        private SKFont? font;
        private SkiaSharp.SKTextBlob? textBlob;
        private SKTypeface? ChineseTypeface;

        /// <summary>
        /// 坐标系画笔
        /// </summary>
        private SKPaint? AxisPaint { get; set; }

        /// <summary>
        /// 刻度线画笔
        /// </summary>
        private SKPaint? TickPaint { get; set; }

        private SKPaint? TextPaint { get; set; }

        /// <summary>
        /// 原点画笔
        /// </summary>
        private SKPaint? OriginPaint { get; set; }

        /// <summary>
        /// 移动线画笔
        /// </summary>
        private SKPaint? DashedLinePaint { get; set; }

        /// <summary>
        /// 数据线画笔
        /// </summary>
        private SKPaint? LinePaint { get; set; }

        private SKPaint? WhitePaint { get; set; }
        private SKPaint? WhitePaint2 { get; set; }

        private bool _skiaInitialized;

        private void EnsureSkiaInitialized()
        {
            if (_skiaInitialized || !OperatingSystem.IsBrowser())
            {
                return;
            }

            path ??= new SKPath();

            AxisPaint = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                Color = SKColors.Black,
                StrokeWidth = 2,
                IsAntialias = true
            };

            TickPaint = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                Color = SKColors.LightBlue,
                StrokeWidth = 1f,
                IsAntialias = false
            };

            TextPaint = new SKPaint
            {
                Color = SKColors.Black,
                IsAntialias = true
            };

            OriginPaint = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                Color = SKColors.Red,
                IsAntialias = true
            };

            DashedLinePaint = new SKPaint
            {
                Color = SKColors.Blue,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1,
                PathEffect = SKPathEffect.CreateDash(new float[] { 10, 5 }, 10)
            };

            LinePaint = new SKPaint
            {
                Color = SKColors.Red,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 3,
                IsAntialias = true,
            };

            WhitePaint = new SKPaint
            {
                Color = SKColors.White,
                Style = SKPaintStyle.Fill,
                StrokeWidth = 1,
            };

            WhitePaint2 = new SKPaint
            {
                Color = SKColors.Yellow,
                Style = SKPaintStyle.Fill,
                StrokeWidth = 10,
            };

            // 先用默认字体绘制，中文字体按需异步下载（仅访问图表页时才产生 17 MB 流量）
            font = new SKFont { Size = 15 };
            _ = EnsureChineseFontAsync();

            _skiaInitialized = true;
        }

        private async Task EnsureChineseFontAsync()
        {
            if (!OperatingSystem.IsBrowser() || ChineseTypeface != null)
                return;

            try
            {
                var uri = new Uri(Navigation.BaseUri.TrimEnd('/') + "/fonts/SIMSUN.TTC");
                var bytes = await Http.GetByteArrayAsync(uri);
                using var stream = new MemoryStream(bytes);
                var typeface = SKTypeface.FromStream(stream);
                if (typeface == null)
                    return;

                ChineseTypeface = typeface;
                var newFont = new SKFont(typeface, 15);
                var oldFont = font;
                font = newFont;
                oldFont?.Dispose();
                canvasView?.Invalidate();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"中文字体加载失败: {ex.Message}");
            }
        }

        protected override async Task OnInitializedAsync()
        {
            GC.Collect();
            canvasStyle = $"overflow: hidden; height:{height}px; width:{width}px;";
            //OperationResource fonts = new OperationResource();
            //// 模拟异步数据加载，例如调用 API
            //string fontUrl = "fonts/SIMSUN2.TTC"; // 替换为你字体文件在wwwroot下的路径
            //var TTCStream = await fonts.GetResource(fontUrl, Http);
            // 下面更快
            EnsureSkiaInitialized();
            await Task.CompletedTask;
        }

        ~SkiaInput()
        {
            Dispose();
        }

        public void Dispose()
        {
            AxisPaint?.Dispose();
            TickPaint?.Dispose();
            TextPaint?.Dispose();
            OriginPaint?.Dispose();
            DashedLinePaint?.Dispose();
            LinePaint?.Dispose();
            WhitePaint?.Dispose();
            WhitePaint2?.Dispose();
            font?.Dispose();
            ChineseTypeface?.Dispose();
            textBlob?.Dispose();
            path?.Dispose();
        }

        private void OnPaintSurface(SKPaintSurfaceEventArgs e)
        {
            EnsureSkiaInitialized();
            DrawCoordinateSystem(e.Surface.Canvas, e.Info);
        }

        /// <summary>
        /// 绘制完整的直角坐标系。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象，包含画布尺寸。</param>
        public void DrawCoordinateSystem(SKCanvas canvas, SKImageInfo info)
        {
            // 清除画布，填充白色背景
            //canvas.Clear(SKColors.LightGoldenrodYellow);

            canvas.Clear(SKColors.White);

            // 保存当前画布状态
            canvas.Save();
            // 变换坐标系
            ApplyCoordinateSystemTransform(canvas, info);

            // 绘制原点 ---
            DrawOriginPoint(canvas);

            // 绘制坐标轴及箭头
            DrawAxes(canvas, info);

            // 绘制刻度线和标签
            DrawTicksAndLabels(canvas, info);

            //  (注意：绘制文本时需要再次反转Y轴(上负下正)，使文字正向显示，而绘数据点就要上正下反)
            canvas.Save();
            canvas.Scale(1, -1);
            //绘点
            //坐标换算
            OnCanva(canvas, info);
            canvas.Restore();
            // 恢复画布状态
        }

        /// <summary>
        /// 应用坐标系变换：移动原点到中心并反转Y轴。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        private void ApplyCoordinateSystemTransform(SKCanvas canvas, SKImageInfo info)
        {
            if (!modifyCenterPoint)
            {
                //centerX = info.Width / 2f; //中兴点x轴
                //centerY = info.Height / 2f;//中兴点y轴

                centerX = 200; //中兴点x轴
                centerY = 200;//中兴点y轴
            }
            canvas.Translate(centerX, centerY); // 移动原点到画布中心
            //canvas.Scale(1, -1); // 反转Y轴方向 (使Y轴向上增加)
        }

        /// <summary>
        /// 绘制实际的原点（通常是一个小点或圆）。
        /// 注意：此方法在坐标系变换后调用，因此 (0,0) 即为新的原点。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        private void DrawOriginPoint(SKCanvas canvas)
        {
            // 绘制一个以 (0,0) 为中心，半径为 3 的小圆作为原点
            canvas.DrawCircle(0, 0, 3, OriginPaint);
        }

        /// <summary>
        /// 绘制X轴、Y轴
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        private void DrawAxes(SKCanvas canvas, SKImageInfo info)
        {
            SKMatrix currentTotalMatrix = canvas.TotalMatrix;
            // 5. 使用 TotalMatrix 将画布原点映射到屏幕/控件坐标系
            originScreenCoords = currentTotalMatrix.MapPoint(new SKPoint(0, 0));
            //计算轴长
            // 绘制X轴
            canvas.DrawLine(new SKPoint(canvas.LocalClipBounds.Left, 0), new SKPoint(canvas.LocalClipBounds.Right, 0), AxisPaint);
            // 绘制Y轴
            canvas.DrawLine(new SKPoint(0, canvas.LocalClipBounds.Top), new SKPoint(0, canvas.LocalClipBounds.Bottom), AxisPaint);
        }

        /// <summary>
        /// 绘制坐标轴上的刻度线和标签。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        private void DrawTicksAndLabels(SKCanvas canvas, SKImageInfo info, bool isPathY = true)
        {
            float tickLength = 5;    // 刻度线长度
            string text;
            int count = 1;

            // 绘制X轴刻度线和标签(负方向)
            for (float x = tickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Left); x += tickSpacingX)
            {
                canvas.DrawLine(-x, -tickLength, -x, tickLength, TickPaint);
                text = "-" + (count * DigitalUnitX).Round(2);
                using (textBlob = SKTextBlob.Create(text, font))
                {
                    canvas.DrawText(textBlob, -x - textBlob.Bounds.Width / 2, tickLength + 15, TextPaint);
                }
                count++;
            }

            count = 1;
            // 绘制X轴刻度线和标签(正方向)
            for (float x = tickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Right); x += tickSpacingX)
            {
                canvas.DrawLine(x, -tickLength, x, tickLength, TickPaint);
                text = (count * DigitalUnitX).Round(2).ToString();
                using (textBlob = SKTextBlob.Create(text, font))
                    canvas.DrawText(textBlob, x - textBlob.Bounds.Width / 2, tickLength + 15, TextPaint);
                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(正方向)
            for (float y = tickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Top); y += tickSpacingY)
            {
                if (isPathY)
                {
                    path.MoveTo(canvas.LocalClipBounds.Left, -y);
                    path.LineTo(canvas.LocalClipBounds.Right, -y);
                    canvas.DrawPath(path, TickPaint);
                }
                else
                    canvas.DrawLine(-tickLength, y, tickLength, -y, TickPaint);
                text = (count * DigitalUnitY).Round(2).ToString();
                using (textBlob = SKTextBlob.Create(text, font))
                    canvas.DrawText(textBlob, -tickLength - textBlob.Bounds.Width + 8, -y + textBlob.Bounds.Height / 2, TextPaint);
                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(负方向)
            for (float y = tickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Bottom); y += tickSpacingY)
            {
                if (isPathY)
                {
                    path.MoveTo(canvas.LocalClipBounds.Left, y);
                    path.LineTo(canvas.LocalClipBounds.Right, y);
                    canvas.DrawPath(path, TickPaint);
                }
                else
                    canvas.DrawLine(-tickLength, y, tickLength, y, TickPaint);
                text = "-" + (count * DigitalUnitY).Round(2);
                using (textBlob = SKTextBlob.Create(text, font))
                    canvas.DrawText(textBlob, -tickLength - textBlob.Bounds.Width + 8, y + textBlob.Bounds.Height / 2, TextPaint);
                count++;
            }
        }

        private System.Timers.Timer _pulseTimer;

        /// <summary>
        /// 绘画内容
        /// </summary>
        /// <param name="canvas"></param>
        /// <param name="info"></param>
        private void OnCanva(SKCanvas canvas, SKImageInfo info)
        {
            SKRect LocalClipBounds = canvas.LocalClipBounds;

            float uh = LocalClipBounds.Size.Height / height;
            float uw = LocalClipBounds.Size.Width / width;
            float xx = LocalClipBounds.Left + uw * currentMousePos.X;
            float yy = LocalClipBounds.Bottom - uh * currentMousePos.Y;

            if (isMouseover) // Y轴反转了（所以top 是负数）
            {
                canvas.DrawLine(
                        new SKPoint(xx, LocalClipBounds.Bottom),
                        new SKPoint(xx, LocalClipBounds.Top),
                        DashedLinePaint);
                canvas.DrawLine(
             new SKPoint(LocalClipBounds.Left, yy),
             new SKPoint(LocalClipBounds.Right, yy),
             DashedLinePaint);
            }

            canvas.DrawRect(0, 100, 100, 16, AxisPaint);
            if (Text.Length > 0)
            {
                //var wl = Text.Length * font.Size;//不同字宽度不一样
                //显示输入的字（超出长度部分优先显示最新的输入）
                string reserveText = Text.ToString();

                // 1. 创建 SKTextBlobBuilder 实例
                using (var builder = new SKTextBlobBuilder())
                {
                    // 3. 获取每个字形的宽度
                    float[] glyphWidths = font.GetGlyphWidths(reserveText);

                    var fontsLen = glyphWidths.Sum();
                    if (fontsLen > 100)
                    {
                        // 存储累积和的列表
                        List<float> prefixSums = new List<float>();

                        float currentSum = 0.0f;
                        foreach (float width in glyphWidths.Reverse())
                        {
                            currentSum += width;
                            prefixSums.Add(currentSum); // 将当前的累积和添加到列表中
                        }

                        var index = prefixSums.FindIndex(it => it - 100 > 0);

                        //var ce = Math.Ceiling(100 / font.Size);
                        reserveText = new string(Text.ToString().TakeLast((int)index).ToArray()); ;
                    }
                    else
                    {
                        reserveText = Text.ToString();
                    }
                    // 2. 获取文本的字形 ID
                    ushort[] glyphs = font.GetGlyphs(reserveText);
                    // 3. 获取每个字形的宽度
                    glyphWidths = font.GetGlyphWidths(reserveText);
                    // 4. 分配一个定位运行 (Positioned Run)
                    SKPositionedRunBuffer run = builder.AllocatePositionedRun(font, glyphs.Length);
                    List<SKPoint> largeDataSet = new List<SKPoint>();
                    largeDataSet.Add(new SKPoint(0, 5f));
                    for (int i = 1; i < glyphs.Length; i++)
                    {
                        largeDataSet.Add(new SKPoint(glyphWidths.Take(i).Sum(), 5f));
                    }
                    ReadOnlySpan<SKPoint> slicedPoints = largeDataSet.ToArray().AsSpan();
                    run.SetGlyphs(glyphs); //字形id
                    run.SetPositions(slicedPoints); //字位置

                    // 6. 构建 SKTextBlob
                    using (SKTextBlob textBlob = builder.Build())
                    {
                        if (textBlob != null)
                        {
                            canvas.Save();
                            //var clipRectangle = SKRect.Create(0, 100, 100, 100);
                            //canvas.DrawRect(clipRectangle, AxisPaint);
                            //canvas.ClipRect(clipRectangle, SKClipOperation.Intersect, true); // true表示抗锯齿
                            canvas.Save();
                            canvas.Scale(1, -1);
                            SKRect rect = new SKRect(0, -100, glyphWidths.Sum(), -100 - font.Size); // 左上角(50,50), 宽度150, 高度100
                            canvas.DrawRect(rect, WhitePaint2);
                            canvas.DrawText(textBlob, 0, -100 - textBlob.Bounds.Height / 2, TextPaint);
                            canvas.Restore();
                            canvas.Restore();
                            if (IsSelect)
                            {
                                //初始化定时器
                                if (_pulseTimer == null)
                                {
                                    _pulseTimer = new System.Timers.Timer(500);
                                    _pulseTimer.Elapsed += CursorTimedEvent;
                                    _pulseTimer.Start();
                                }
                                else
                                    _pulseTimer.Start();

                                if (!isHideCursor)
                                    canvas.DrawLine(
                                        new SKPoint(0 + glyphWidths.Sum() + 2, 100 + largeDataSet.Last().Y - 5),
                                        new SKPoint(0 + glyphWidths.Sum() + 2, 100 + largeDataSet.Last().Y + font.Size - 5), AxisPaint);
                            }
                            else
                            {
                            }
                        }
                    }
                }

                return;
            }
        }

        private bool isHideCursor = false;

        private void CursorTimedEvent(Object source, ElapsedEventArgs e)
        {
            if (IsSelect)
            {
                isHideCursor = !isHideCursor;
                canvasView.Invalidate();
            }
            else
            {
                _pulseTimer.Stop();
                //_pulseTimer.Dispose(); _pulseTimer = null;
                isHideCursor = false; canvasView.Invalidate();
            }
        }

        /// <summary>
        /// 修改刻度比例
        /// </summary>
        private void 更新()
        {
            canvasView.Invalidate();
        }

        private void 左移()
        {
            centerX -= 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 右移()
        {
            centerX += 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 下移()
        {
            centerY += 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 上移()
        {
            centerY -= 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void OnClickImg()
        {
            //引发画布更新绘图
            canvasView.Invalidate();
        }

        #region 交互

        private SKPoint currentMousePos = new SKPoint(10, 10);
        private bool isMouseover = false;
        private float ScreenX;
        private float ScreenY;
        private float ClientX;
        private float ClientY;
        private float OffsetX;
        private float OffsetY;
        private float PageX;
        private float PageY;
        private float MovementX;
        private float MovementY;

        private DateTime _lastUpdateTime = DateTime.MinValue;

        // 定义最小更新间隔，例如大约 60 FPS (1000ms / 60 = 16.67ms)
        private readonly TimeSpan _minUpdateInterval = TimeSpan.FromMilliseconds(50);

        // 你可以根据需求选择 33ms (~30 FPS) 或 50ms (~20 FPS)。
        public void Onmousemove(MouseEventArgs e)
        {
            DateTime now = DateTime.UtcNow; // 使用 UtcNow 获得更一致的时间
            if ((now - _lastUpdateTime) < _minUpdateInterval)
            {
                return;
            }
            _lastUpdateTime = now;
            currentMousePos.X = (float)e.OffsetX;
            currentMousePos.Y = (float)e.OffsetY;
            ScreenX = (float)e.ScreenX;
            ScreenY = (float)e.ScreenY;
            ClientX = (float)e.ClientX;
            ClientY = (float)e.ClientY;
            OffsetX = (float)e.OffsetX;
            OffsetY = (float)e.OffsetY;
            PageX = (float)e.PageX;
            PageY = (float)e.PageY;
            MovementX = (float)e.MovementX;
            MovementY = (float)e.MovementY;
            canvasView.Invalidate();
        }

        public void Onmousewheel(WheelEventArgs e)
        {
            return;
            DigitalUnitX += (float)e.DeltaY * 0.1f;
            DigitalUnitY += (float)e.DeltaY * 0.1f;
            canvasView.Invalidate();
        }

        public void Onmouseover(MouseEventArgs e)
        {
            isMouseover = true;
        }

        public void Onmouseleave(MouseEventArgs e)
        {
            isMouseover = false;
            canvasView.Invalidate();
        }

        public void OnMouseDown(MouseEventArgs e)
        {
            if (e.Buttons == 1) // Left mouse button
            {
            }
        }

        public void OnMouseUp(MouseEventArgs e)
        {
        }

        #endregion 交互
    }
}