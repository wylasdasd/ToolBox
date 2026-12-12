using MathNet.Numerics;
using Microsoft.AspNetCore.Components.Web;
using SkiaSharp;
using SkiaSharp.Views.Blazor;
using System.Timers;
using WebBlazor.Shared.SkiaCanvas;

namespace WebBlazor.Client.Compoents
{
    public partial class GeneralChart
    {
        private SKCanvasView canvasView;

        private float width = 400;
        private float height = 400;
        private string canvasStyle;

        // 缩放因子：每个单位长度代表的像素数
        private float _digitalUnitX = 1f;

        public float DigitalUnitX
        {
            get => _digitalUnitX;
            set
            {
                if (value > 0) // 确保缩放因子为正
                {
                    _digitalUnitX = value;
                    TDProportionX = TickSpacingX / DigitalUnitX;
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
                    TDProportionY = TickSpacingY / DigitalUnitY;
                }
            }
        }

        private float tickSpacingX = 50; // X轴刻度间距

        public float TickSpacingX
        {
            get => tickSpacingX;
            set
            {
                if (value > 0) // 确保刻度间距为正
                {
                    tickSpacingX = value;
                    TDProportionX = TickSpacingX / DigitalUnitX;
                }
            }
        }

        private float tickSpacingY = 50; // Y轴刻度间距

        public float TickSpacingY
        {
            get => tickSpacingY;
            set
            {
                if (value > 0) // 确保刻度间距为正
                {
                    tickSpacingY = value;
                    TDProportionY = TickSpacingY / DigitalUnitY;
                }
            }
        }

        /// <summary>
        ///   TickSpacingX / DigitalUnitX
        /// </summary>
        public float TDProportionX;

        /// <summary>
        ///   TickSpacingY / DigitalUnitY
        /// </summary>
        public float TDProportionY;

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

        private bool _skiaInitialized;

        public GeneralChart()
        {
            TDProportionX = TickSpacingX / DigitalUnitX;
            TDProportionY = TickSpacingY / DigitalUnitY;
        }

        private void EnsureSkiaInitialized()
        {
            if (_skiaInitialized || !OperatingSystem.IsBrowser())
            {
                return;
            }

            path = new SKPath();
            font ??= new SKFont();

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

            _skiaInitialized = true;
        }

        ~GeneralChart()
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
            font?.Dispose();
            ChineseTypeface?.Dispose();
            textBlob?.Dispose();
            path?.Dispose();
        }

        private void OnPaintSurface(SKPaintSurfaceEventArgs e)
        {
            EnsureSkiaInitialized();
            // e 里面的Canvas  和 Info 不能做全局变量（在blazor）
            DrawCoordinateSystem(e.Surface.Canvas, e.Info);

            //StateHasChanged();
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
            canvas.Restore();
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
            canvas.DrawCircle(0, 0, 3, OriginPaint!);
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
            canvas.DrawLine(new SKPoint(canvas.LocalClipBounds.Left, 0), new SKPoint(canvas.LocalClipBounds.Right, 0), AxisPaint!);
            // 绘制Y轴
            canvas.DrawLine(new SKPoint(0, canvas.LocalClipBounds.Top), new SKPoint(0, canvas.LocalClipBounds.Bottom), AxisPaint!);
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
            for (float x = TickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Left); x += TickSpacingX)
            {
                canvas.DrawLine(-x, -tickLength, -x, tickLength, TickPaint!);
                text = "-" + (count * DigitalUnitX).Round(2);
                using (textBlob = SKTextBlob.Create(text, font!))
                {
                    canvas.DrawText(textBlob, -x - textBlob.Bounds.Width / 2, tickLength + 15, TextPaint!);
                }
                count++;
            }

            count = 1;
            // 绘制X轴刻度线和标签(正方向)
            for (float x = TickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Right); x += TickSpacingX)
            {
                canvas.DrawLine(x, -tickLength, x, tickLength, TickPaint!);
                text = (count * DigitalUnitX).Round(2).ToString();
                using (textBlob = SKTextBlob.Create(text, font!))
                    canvas.DrawText(textBlob, x - textBlob.Bounds.Width / 2, tickLength + 15, TextPaint!);
                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(正方向)
            for (float y = TickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Top); y += TickSpacingY)
            {
                if (isPathY)
                {
                    path!.MoveTo(canvas.LocalClipBounds.Left, -y);
                    path.LineTo(canvas.LocalClipBounds.Right, -y);
                    canvas.DrawPath(path, TickPaint!);
                }
                else
                    canvas.DrawLine(-tickLength, y, tickLength, -y, TickPaint!);
                text = (count * DigitalUnitY).Round(2).ToString();
                using (textBlob = SKTextBlob.Create(text, font!))
                    canvas.DrawText(textBlob, -tickLength - textBlob.Bounds.Width + 8, -y + textBlob.Bounds.Height / 2, TextPaint!);
                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(负方向)
            for (float y = TickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Bottom); y += TickSpacingY)
            {
                if (isPathY)
                {
                    path!.MoveTo(canvas.LocalClipBounds.Left, y);
                    path.LineTo(canvas.LocalClipBounds.Right, y);
                    canvas.DrawPath(path, TickPaint!);
                }
                else
                    canvas.DrawLine(-tickLength, y, tickLength, y, TickPaint!);
                text = "-" + (count * DigitalUnitY).Round(2);
                using (textBlob = SKTextBlob.Create(text, font!))
                    canvas.DrawText(textBlob, -tickLength - textBlob.Bounds.Width + 8, y + textBlob.Bounds.Height / 2, TextPaint!);
                count++;
            }
        }

        private System.Timers.Timer _pulseTimer;

        /// <summary>
        /// 获取对应坐标系的点
        /// </summary>
        /// <param name="sp"></param>
        /// <returns></returns>
        private SKPoint GetRealDrawPoint(SKPoint sp)
        {
            var po = new SKPoint();
            po.X = GetRealDrawX(sp.X);
            po.Y = GetRealDrawY(sp.Y);
            return po;
        }

        /// <summary>
        /// 获取对应坐标系的点
        /// </summary>
        /// <param name="sp"></param>
        /// <returns></returns>
        private SKPoint GetRealDrawPoint(float x, float y)
        {
            var po = new SKPoint();
            po.X = GetRealDrawX(x);
            po.Y = GetRealDrawY(y);
            return po;
        }

        /// <summary>
        /// 获取对应坐标系的X
        /// </summary>
        /// <param name="sp"></param>
        /// <returns></returns>
        private float GetRealDrawX(float x)
        {
            return x * TDProportionX; ;
        }

        /// <summary>
        /// 获取对应坐标系的X
        /// </summary>
        /// <param name="sp"></param>
        /// <returns></returns>
        private float GetRealDrawY(float y)
        {
            return y * TDProportionY;
        }

        /// <summary>
        /// 绘画内容
        /// </summary>
        /// <param name="canvas"></param>
        /// <param name="info"></param>
        private void OnCanva(SKCanvas canvas, SKImageInfo info)
        {
            #region 用数据画图

            SKPoint sp = new SKPoint(0, 0);
            List<SKPoint> points = new List<SKPoint>();
            CatmullRomSpline catmullRomSpline = new CatmullRomSpline();
            for (int x = -1; x <= 100; x++)
            {
                float y = (float)(Math.Sin(x) * 100);
                canvas.DrawCircle(sp, 5, OriginPaint!);
                points.Add(sp);
                sp = GetRealDrawPoint(x, y);
            }
            SKRect LocalClipBounds = canvas.LocalClipBounds;
            float uh = LocalClipBounds.Size.Height / height;
            float uw = LocalClipBounds.Size.Width / width;
            // 鼠标偏移换算
            float xx = LocalClipBounds.Left + uw * currentMousePos.X;
            float yy = LocalClipBounds.Bottom - uh * currentMousePos.Y;
            using SKPath path = catmullRomSpline.CreateCatmullRomSplinePath(points);
            canvas.DrawPath(path, LinePaint!);

            #endregion 用数据画图

            if (isMouseover) // Y轴反转了（所以top 是负数）
            {
                float tx = points.Min(it => Math.Abs(it.X - xx));
                SKPoint? minPoint = points.FirstOrDefault(it => Math.Abs(it.X - xx) <= tx);
                canvas.DrawLine(
                              new SKPoint(minPoint.Value.X, LocalClipBounds.Bottom),
                              new SKPoint(minPoint.Value.X, LocalClipBounds.Top),
                              DashedLinePaint!);
                canvas.DrawLine(
                              new SKPoint(LocalClipBounds.Left, minPoint.Value.Y),
                              new SKPoint(LocalClipBounds.Right, minPoint.Value.Y),
                              DashedLinePaint!);

                //初始化定时器
                if (_pulseTimer == null)
                {
                    _pulseTimer = new System.Timers.Timer(200);
                    _pulseTimer.Elapsed += OnCanvaAnimalOnTimedEvent;
                }
                _pulseTimer.Start();
                bool hasDirt = _pulseTimer == null ? false : true;
                if (hasDirt)
                {
                    ///局部刷新
                    var dirtyRect = SKRect.Create(
                   minPoint.Value.X - 10,
                   minPoint.Value.Y - 10,
                    20,
                    20);

                    canvas.Save();
                    canvas.ClipRect(dirtyRect, SKClipOperation.Intersect);
                    canvas.DrawCircle(minPoint.Value, 300, OriginPaint!);
                    canvas.DrawCircle(minPoint.Value, count, WhitePaint!);

                    canvas.Restore();
                }

                //canvas.DrawCircle(minPoint.Value, count, WhitePaint);

                //非磁吸
                //canvas.DrawLine(
                //        new SKPoint(xx, LocalClipBounds.Bottom),
                //        new SKPoint(xx, LocalClipBounds.Top),
                //        DashedLinePaint);
            }
        }

        private int count = 1;

        private void OnCanvaAnimalOnTimedEvent(Object source, ElapsedEventArgs e)
        {
            count++;

            //Console.WriteLine("The Elapsed event was raised at {0:HH:mm:ss.fff}", e.SignalTime);
            if (count == 4)
            {
                count = 0;
            }
            canvasView.Invalidate();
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
            // if (_isDragging)
            {
                // currentMousePos = new SKPoint((float)e.OffsetX, (float)e.OffsetY);
                // 计算鼠标在屏幕上的移动量
                // float dx = currentMousePos.X - _lastMousePos.X;
                // float dy = currentMousePos.Y - _lastMousePos.Y;

                // _lastMousePos = currentMousePos;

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
            _pulseTimer.Stop();
            //_pulseTimer.Dispose();
            //_pulseTimer = null;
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