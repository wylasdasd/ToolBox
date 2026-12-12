using MathNet.Numerics;
using SkiaSharp;

namespace WebBlazor.Shared.SkiaCanvas
{
    public class CoordinateSystem : CoordinateSystemHelp
    {
        /// <summary>
        /// 绘制完整的直角坐标系。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象，包含画布尺寸。</param>
        public void DrawCoordinateSystem(SKCanvas canvas, SKImageInfo? info)
        {
            if (!IsDrawCoordinateSystem)
            {
                return;
            }

            // 清除画布，填充白色背景
            //canvas.Clear(SKColors.LightGoldenrodYellow);
            canvas.Clear(SKColors.White);

            // 保存当前画布状态
            canvas.Save();

            // 变换坐标系
            ApplyTransform(canvas, info);

            // 绘制坐标轴
            DrawOriginPointAndAxes(canvas, info);

            // 绘制刻度线和标签
            DrawTicksAndLabels(canvas, info);

            //canvas.Save();
            //canvas.Scale(1, -1);

            //父图
            DrawBaseCanva(canvas, info);

            //子图
            DrawChildCanvans(canvas, info);
            //canvas.Restore();
            // 恢复画布状态
            canvas.Restore();
        }

        /// <summary>
        /// 应用坐标系变换：移动原点到中心并反转Y轴。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        public virtual void ApplyTransform(SKCanvas canvas, SKImageInfo? info)
        {
            if (IsCenter)
            {
                SetCenter(canvas);
            }

            canvas.Translate(centerX, centerY); // 移动原点到画布中心
            //canvas.Scale(1, -1); // 反转Y轴方向 (使Y轴向上增加)
        }

        /// <summary>
        /// 绘制X轴、Y轴
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        public virtual void DrawOriginPointAndAxes(SKCanvas canvas, SKImageInfo? info)
        {
            //SKMatrix currentTotalMatrix = canvas.TotalMatrix;
            //绘制原点
            canvas.DrawCircle(0, 0, 3, paint.SetPaint(color: SKColors.Red));
            // 使用 TotalMatrix 将画布原点映射到屏幕/控件坐标系
            //var originScreenCoords = currentTotalMatrix.MapPoint(new SKPoint(0, 0));
            //计算轴长
            // 绘制X轴
            canvas.DrawLine(new SKPoint(canvas.LocalClipBounds.Left, 0), new SKPoint(canvas.LocalClipBounds.Right, 0), paint.SetPaint(color: SKColors.Black, strokeWidth: 2));
            // 绘制Y轴
            canvas.DrawLine(new SKPoint(0, canvas.LocalClipBounds.Top), new SKPoint(0, canvas.LocalClipBounds.Bottom), paint.SetPaint(color: SKColors.Black, strokeWidth: 2));
        }

        /// <summary>
        /// 绘制坐标轴上的刻度线和标签。
        /// </summary>
        /// <param name="canvas">SKCanvas 对象。</param>
        /// <param name="info">SKImageInfo 对象。</param>
        private void DrawTicksAndLabels(SKCanvas canvas, SKImageInfo? info)
        {
            float tickLength = 5;    // 刻度线长度
            string text;

            int count = 1;
            // 绘制X轴刻度线和标签(负方向)
            for (float x = TickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Left); x += TickSpacingX)
            {
                text = "-" + (count * DigitalUnitX).Round(2).ToString();
                DrawTicks(canvas, new SKPoint(-x, -tickLength), new SKPoint(-x, tickLength), new SKPoint(0, 20), text);

                count++;
            }

            count = 1;
            // 绘制X轴刻度线和标签(正方向)
            for (float x = TickSpacingX; x <= Math.Abs(canvas.LocalClipBounds.Right); x += TickSpacingX)
            {
                text = (count * DigitalUnitX).Round(2) + "";
                DrawTicks(canvas, new SKPoint(x, -tickLength), new SKPoint(x, tickLength), new SKPoint(0, 20), text);

                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(正方向)
            for (float y = TickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Top); y += TickSpacingY)
            {
                text = (count * DigitalUnitY).Round(2).ToString();
                DrawTicks(canvas, new SKPoint(-tickLength, -y), new SKPoint(tickLength, -y), new SKPoint(-10, 5), text, false);

                count++;
            }

            count = 1;
            // 绘制Y轴刻度线和标签(负方向)
            for (float y = TickSpacingY; y <= Math.Abs(canvas.LocalClipBounds.Bottom); y += TickSpacingY)
            {
                text = "-" + (count * DigitalUnitY).Round(2);
                DrawTicks(canvas, new SKPoint(-tickLength, y), new SKPoint(tickLength, y), new SKPoint(-10, 5), text, false);

                count++;
            }
        }

        /// <summary>
        /// 绘画主图内容
        /// </summary>
        /// <param name="canvas"></param>
        /// <param name="info"></param>
        public virtual void DrawBaseCanva(SKCanvas canvas, SKImageInfo? info)
        {
        }

        public bool IsCenter { get; set; } = true;

        public virtual void SetCenter(SKCanvas canvas)
        {
            centerX = (canvas.LocalClipBounds.Right - canvas.LocalClipBounds.Left) / 2;
            centerY = (canvas.LocalClipBounds.Bottom - canvas.LocalClipBounds.Top) / 2;
        }

        public virtual void DrawChildCanvans(SKCanvas canvas, SKImageInfo? info)
        {
            int subCanvasWidth = (int)canvas.LocalClipBounds.Width;
            int subCanvasHeight = (int)canvas.LocalClipBounds.Height;
            SKImageInfo subImageInfo = new SKImageInfo(subCanvasWidth, subCanvasHeight);
            SKPoint point;

            using (SKSurface subSurface = SKSurface.Create(subImageInfo)) // 获取子 Surface
            using (var subCanvas = subSurface.Canvas)   // 获取子 Canvas
            {
                point = DrawChildCanvans(subCanvas);
                using (SKImage subImage = subSurface.Snapshot())
                {
                    // 这个已过时
                    // --- 将 SKImage 绘制到主画布 ---
                    //using (SKPaint drawImagePaint = new SKPaint
                    //{
                    //    IsAntialias = true, // <-- 确保这里是 true，平滑图像的整体边界
                    //    //SKSamplingOptions = SKSamplingOptions.Low
                    //})
                    {
                        // --- 创建 SKSamplingOptions ---
                        //使用线性过滤 (默认且常用)
                        SKSamplingOptions linearSampling = new SKSamplingOptions(SKFilterMode.Linear);

                        // 将 subImage 绘制到主画布的中心位置
                        canvas.DrawImage(subImage,
                                        point,
                                         linearSampling);
                    }
                } // subImage 在这里被释放
            }

            //下面第二种
            //using (SKBitmap subBitmap = new SKBitmap(subImageInfo))
            //{
            //    // 为 SKBitmap 创建 SKCanvas (这就是你的“子画布”)
            //    using (SKCanvas subCanvas = new SKCanvas(subBitmap))
            //    {
            //        point = DrawChildCanvans(subCanvas);
            //    }
            //    using (SKPaint drawBitmapPaint = new SKPaint
            //    {
            //        IsAntialias = true // <-- 确保这里开启抗锯齿
            //        ,
            //        FilterQuality = SKFilterQuality.Low
            //    })
            //    {
            //        SKSamplingOptions linearSampling = new SKSamplingOptions(SKFilterMode.Linear);
            //        canvas.DrawBitmap(subBitmap, point, drawBitmapPaint);
            //    }
            //}
        }

        public virtual SKPoint DrawChildCanvans(SKCanvas subCanvas)
        {
            return new SKPoint(0, 0);
        }
    }

    public abstract class CoordinateSystemHelp
    {
        public CoordinateSystemHelp()
        {
            font = new SKFont();
            TDProportionX = TickSpacingX / DigitalUnitX;
            TDProportionY = TickSpacingY / DigitalUnitY;
        }

        ~CoordinateSystemHelp()
        {
            Dispose();
        }

        public bool IsDrawCoordinateSystem = true;

        public bool isPathY { get; set; } = true;
        public bool isPathX { get; set; } = true;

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

        public BrushPaint paint = new BrushPaint(new SKPaint());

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

        public float centerX;
        public float centerY;

        public System.Timers.Timer _pulseTimer;
        protected SKPath path = new SKPath();
        public SKFont font;
        private SkiaSharp.SKTextBlob? textBlob;
        private SKTypeface ChineseTypeface;

        public void Dispose()
        {
            font?.Dispose();
            ChineseTypeface?.Dispose();
            textBlob?.Dispose();
            path?.Dispose();
        }

        public void DrawTicks(SKCanvas canvas, SKPoint point1, SKPoint point2, SKPoint offsetPoint, string text, bool PathX = true)
        {
            if (isPathX && PathX)
            {
                canvas.DrawLine(new SKPoint(point1.X, canvas.LocalClipBounds.Bottom), new SKPoint(point2.X, canvas.LocalClipBounds.Top)
                            , paint.SetPaint(color: SKColors.LightBlue, style: SKPaintStyle.Stroke, isAntialias: true));
            }
            else if (!isPathX && PathX)
            {
                canvas.DrawLine(point1, point2
                               , paint.SetPaint(color: SKColors.LightBlue, style: SKPaintStyle.Stroke, isAntialias: true));
            }

            if (isPathY && !PathX)
            {
                canvas.DrawLine(new SKPoint(canvas.LocalClipBounds.Left, point1.Y), new SKPoint(canvas.LocalClipBounds.Right, point1.Y)
                            , paint.SetPaint(color: SKColors.LightBlue, style: SKPaintStyle.Stroke, isAntialias: true));
            }
            else if (!isPathY && !PathX)
            {
                canvas.DrawLine(point1, point2
                               , paint.SetPaint(color: SKColors.LightBlue, style: SKPaintStyle.Stroke, isAntialias: true));
            }

            //if (isDrawX)
            //    point1.Y -= (font.Metrics.Top - font.Metrics.Bottom);
            //else
            //{
            //    //point1.X -= (font.MeasureText(text) / 2); //(font.MeasureText(text) 是文本宽度
            //    point1.Y -= ((font.Metrics.Top - font.Metrics.Bottom) / 2);
            //}
            //这个point 是文本框最下面那条边的中点

            point1.X += offsetPoint.X;
            point1.Y += offsetPoint.Y;
            canvas.DrawText(text, point1, SKTextAlign.Center, font, paint.SetPaint(SKColors.Black));

            var tlen = Math.Abs((point1.X - point2.X) + (point1.Y - point2.Y)) / 2;
            /// textblob 能拿到更精准的更细腻的处理
            //if (isDrawX)
            //    using (textBlob = SKTextBlob.Create(text, font))
            //    {
            //        //textBlob.Bounds 有文本框的距离信息
            //        canvas.DrawText(textBlob, point1.X, 0, paint.SetPaint(SKColors.Black));
            //    }
            //else
            //    using (textBlob = SKTextBlob.Create(text, font))
            //    {
            //        //textBlob.Bounds 有文本框的距离信息
            //        canvas.DrawText(textBlob, point1.X - textBlob.Bounds.Width / 2, point1.Y + textBlob.Bounds.Height, paint.SetPaint(SKColors.Black));
            //    }
        }

        // 计算最短距离
        private double CalculateDistanceSquared(SKPoint p1, SKPoint p2)
        {
            float dx = p1.X - p2.X;
            float dy = p1.Y - p2.Y;
            return Math.Sqrt(dx * dx + dy * dy);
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
    }
}