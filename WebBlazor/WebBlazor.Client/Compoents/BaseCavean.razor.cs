using Microsoft.AspNetCore.Components.Web;
using SkiaSharp;
using SkiaSharp.Views.Blazor;
using System.Timers;
using WebBlazor.Shared.SkiaCanvas;

namespace WebBlazor.Client.Compoents
{
    public partial class BaseCavean
    {
        public SKCanvasView canvasView;

        public float width = 400;
        public float height = 400;
        private string canvasStyle;
        public MyCanvaDemo coordinateSystem;

        public BaseCavean()
        {
            coordinateSystem = new MyCanvaDemo(width, height);
            coordinateSystem.Caller = this;
            coordinateSystem.IsCenter = false;
            coordinateSystem.centerX = 200;
            coordinateSystem.centerY = 200;
            coordinateSystem.isPathX = false;
            DigitalUnitX = 1;
        }

        //X刻度
        public float DigitalUnitX
        {
            get => coordinateSystem.DigitalUnitX;
            set
            {
                if (value > 0) // 确保缩放因子为正
                {
                    coordinateSystem.DigitalUnitX = value;
                }
            }
        }

        //Y刻度
        public float DigitalUnitY
        {
            get => coordinateSystem.DigitalUnitY;
            set
            {
                if (value > 0) // 确保缩放因子为正
                {
                    coordinateSystem.DigitalUnitY = value;
                }
            }
        }

        // X轴刻度间距
        public float TickSpacingX
        {
            get => coordinateSystem.TickSpacingX;
            set
            {
                if (value > 0) // 确保刻度间距为正
                {
                    coordinateSystem.TickSpacingX = value;
                }
            }
        }

        // Y轴刻度间距
        public float TickSpacingY
        {
            get => coordinateSystem.TickSpacingY;
            set
            {
                if (value > 0) // 确保刻度间距为正
                {
                    coordinateSystem.TickSpacingY = value;
                }
            }
        }

        private bool modifyCenterPoint = false;

        private float CenterX { get => coordinateSystem.centerX; set => coordinateSystem.centerX = value; }
        private float CenterY { get => coordinateSystem.centerY; set => coordinateSystem.centerY = value; }

        private SKFont font;

        private SKTypeface ChineseTypeface;

        ~BaseCavean()
        {
            Dispose();
        }

        private void OnPaintSurface(SKPaintSurfaceEventArgs e)
        {
            // e 里面的Canvas  和 Info 不能做全局变量（在blazor）
            coordinateSystem.DrawCoordinateSystem(e.Surface.Canvas, e.Info);

            StateHasChanged();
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
            CenterX -= 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 右移()
        {
            CenterX += 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 下移()
        {
            CenterY += 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void 上移()
        {
            CenterY -= 100;
            modifyCenterPoint = true;
            canvasView.Invalidate();
        }

        private void OnClickImg()
        {
            //引发画布更新绘图
            canvasView.Invalidate();
        }

        #region 交互

        private SKPoint currentMousePos { get => coordinateSystem.currentMousePos; set => coordinateSystem.currentMousePos = value; }
        public System.Timers.Timer _pulseTimer { get => coordinateSystem._pulseTimer; set => coordinateSystem._pulseTimer = value; }
        private bool isMouseover { get => coordinateSystem.isMouseover; set => coordinateSystem.isMouseover = value; }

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
                currentMousePos = new SKPoint((float)e.OffsetX, (float)e.OffsetY);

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

    /// <summary>
    /// 不转换坐标的情况下
    /// </summary>
    public partial class BaseCavean
    {
        ///// <summary>
        ///// 因为坐标会变，画圆应该用椭圆画
        ///// </summary>
        ///// <param name="canvas"></param>
        ///// <param name="info"></param>
        ///// <param name="p1"></param>
        ///// <param name="distance"></param>
        ///// <param name="paint"></param>
        //public void DrawCircle(SKCanvas canvas, SKImageInfo info, SKPoint p1, float distance, SKPaint paint)
        //{
        //    //canvas.DrawCircle(p1.X* TDProportionX, -p1.Y* TDProportionY, distance, paint);
        //    var distanceX = SetX(distance);
        //    var distanceY = SetY(-distance);

        //    SKRect anotherOvalRect = new SKRect
        //                                      (SetX(p1.X) - distanceX,
        //                                        SetY(p1.Y) - distanceY,
        //                                        SetX(p1.X) + distanceX,
        //                                        SetY(p1.Y) + distanceY);
        //    canvas.DrawOval(anotherOvalRect, paint);
        //}
    }

    public class MyCanvaDemo : CoordinateSystem
    {
        private float width;
        private float height;
        public bool isMouseover = false;
        public BaseCavean Caller;

        public MyCanvaDemo(float _width, float _height)
        {
            width = _width; height = _height;
        }

        private int count = 1;
        public SKPoint currentMousePos = new SKPoint(10, 10);

        private void OnCanvaAnimalOnTimedEvent(Object source, ElapsedEventArgs e)
        {
            count++;

            //Console.WriteLine("The Elapsed event was raised at {0:HH:mm:ss.fff}", e.SignalTime);
            if (count == 4)
            {
                count = 0;
            }
            Caller.canvasView.Invalidate();
        }

        private SKPoint GetRealDrawPoint(float x, float y)
        {
            var po = new SKPoint();
            po.X = x * TDProportionX;
            po.Y = y * TDProportionY * -1;// 这里的-1 是为了不用scale(1,-1)
            return po;
        }

        public override void DrawBaseCanva(SKCanvas canvas, SKImageInfo? info)
        {
            canvas.Save();
            //canvas.Scale(1, -1);
            ;
            SKPoint sp = new SKPoint(0, 0);
            List<SKPoint> points = new List<SKPoint>();
            CatmullRomSpline catmullRomSpline = new CatmullRomSpline();
            for (int x = -1; x <= 100; x++)
            {
                float y = (float)(Math.Sin(x) * 100);
                canvas.DrawCircle(sp, 5, paint.SetPaint(color: SKColors.Black, strokeWidth: 1, style: SKPaintStyle.Fill, isAntialias: true));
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
            canvas.DrawPath(path, paint.SetPaint(color: SKColors.Black, strokeWidth: 1, style: SKPaintStyle.Stroke, isAntialias: true));

            if (isMouseover) // Y轴反转了（所以top 是负数）
            {
                float tx = points.Min(it => Math.Abs(it.X - xx));
                SKPoint? minPoint = points.FirstOrDefault(it => Math.Abs(it.X - xx) <= tx);
                canvas.DrawLine(
                              new SKPoint(minPoint.Value.X, LocalClipBounds.Bottom),
                              new SKPoint(minPoint.Value.X, LocalClipBounds.Top),
                               paint.SetPaint(color: SKColors.Red, strokeWidth: 3, style: SKPaintStyle.Stroke, isAntialias: true));
                canvas.DrawLine(
                              new SKPoint(LocalClipBounds.Left, minPoint.Value.Y),
                              new SKPoint(LocalClipBounds.Right, minPoint.Value.Y),
                               paint.SetPaint(color: SKColors.Red, strokeWidth: 3, style: SKPaintStyle.Stroke, isAntialias: true));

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
                    canvas.DrawCircle(minPoint.Value, 300, paint.SetPaint(color: SKColors.Black, strokeWidth: 1, style: SKPaintStyle.Fill, isAntialias: true));
                    canvas.DrawCircle(minPoint.Value, count, paint.SetPaint(color: SKColors.White, strokeWidth: 1, style: SKPaintStyle.Fill, isAntialias: true));

                    canvas.Restore();
                }

                //canvas.Scale(1, -1);

                base.DrawBaseCanva(canvas, info);
            }
            canvas.Restore();
        }

        public override SKPoint DrawChildCanvans(SKCanvas canvas)
        {
            //SKRect rect = SKRect.Create(50, 50, 100, 100);

            //// 2. 定义圆角的半径 (X轴和Y轴方向的半径)
            //float cornerRadius = 30; // 调整这个值来改变圆角的弧度

            //// 3. 设置绘制边框的画笔
            //using (SKPaint borderPaint = new SKPaint
            //{
            //    Style = SKPaintStyle.Stroke,   // 设置为描边模式
            //    Color = SKColors.DarkBlue,     // 边框颜色
            //    StrokeWidth = 2,               // 边框粗细
            //    IsAntialias = true              // 开启抗锯齿，使边框平滑
            //})
            //{
            //    // 4. 绘制圆角矩形边框
            //    canvas.DrawRoundRect(rect, cornerRadius, cornerRadius, borderPaint);
            //}

            var rect = SKRect.Create(50, 50, 50, 50);
            var rect3 = SKRect.Create(45, 45, 50, 50);
            var rect2 = SKRect.Create(45, 45, 20, 15);
            SKRect anotherOvalRect = SKRect.Create(50, 50, 30, 20);
            SKPath clipShapePath = new SKPath();
            clipShapePath.AddRect(rect3);
            SKPath bitPath = new SKPath();
            bitPath.AddRect(rect2);
            SKPath ovalPath = new SKPath();

            clipShapePath.Op(bitPath, SKPathOp.Intersect, ovalPath);

            canvas.DrawRect(rect, paint.SetPaint(color: SKColors.Black, strokeWidth: 1, style: SKPaintStyle.Stroke, isAntialias: true));
            //canvas.Clear(SKColor.Empty);
            // 应用裁剪矩形
            var pa = paint.SetPaint(color: SKColors.Yellow, strokeWidth: 1, style: SKPaintStyle.Fill, isAntialias: true);
            //pa.BlendMode = SKBlendMode.Xor ;
            canvas.DrawPath(ovalPath, pa);
            var pa1 = paint.SetPaint(color: SKColors.Yellow, strokeWidth: 1, style: SKPaintStyle.Fill, isAntialias: true);
            pa1.BlendMode = SKBlendMode.Xor;
            canvas.DrawPath(ovalPath, pa1);
            canvas.DrawOval(anotherOvalRect, paint.SetPaint(color: SKColors.Black, strokeWidth: 1, style: SKPaintStyle.Stroke, isAntialias: true));

            SKRect clipArea = SKRect.Create(49, 49, 100, 100);
            // 应用裁剪矩形
            //canvas.ClipRect(clipArea);

            //pa.BlendMode = SKBlendMode.Xor;
            //canvas.DrawLine(50, 50, 65, 50, pa);

            return new SKPoint(0, 0);

            // 子画布背景仍然可以设置为透明或不透明

            //// 1. 创建椭圆的路径
            //SKPath ovalPath = new SKPath();
            //ovalPath.AddOval(SKRect.Create(40, 90, 80, 50)); // 你的原始椭圆形状

            //// 2. 创建一个“裁剪工具”的路径 (一个矩形)
            //// 这个矩形定义了你希望保留椭圆的哪个部分。
            //// 如果你想保留黑色方框内的椭圆部分，那么这个矩形就是黑色方框。
            //SKPath clipShapePath = new SKPath();
            //clipShapePath.AddRect(SKRect.Create(50, 50, 100, 100)); // 你的“黑色方框”路径

            //// 3. 执行路径的交集操作 (Intersect)
            //// 结果是椭圆与矩形的重叠部分
            //SKPath clippedOvalPath = new SKPath();
            //// PathOp.Intersect: 计算两个路径的交集。只有两者都存在的区域会被保留。
            //ovalPath.Op(clipShapePath, SKPathOp.Intersect, clippedOvalPath);

            //// 4. 绘制新生成的被裁剪的椭圆路径
            //using (SKPaint clippedOvalPaint = new SKPaint
            //{
            //    Color = SKColors.Red, // 颜色
            //    Style = SKPaintStyle.Fill, // 填充
            //    IsAntialias = true // 确保边缘平滑
            //})
            //{
            //    canvas.DrawPath(clippedOvalPath, clippedOvalPaint);
            //}

            //// 绘制原始的黑色方框边框（仅用于对比）
            //using (SKPaint borderPaint = new SKPaint
            //{
            //    Style = SKPaintStyle.Stroke,
            //    Color = SKColors.Black,
            //    StrokeWidth = 2,
            //    IsAntialias = true
            //})
            //{
            //    canvas.DrawPath(clipShapePath, borderPaint);
            //}

            //// 释放路径资源
            //ovalPath.Dispose();
            //clipShapePath.Dispose();
            //clippedOvalPath.Dispose();

            //return new SKPoint(0, 0);
        }
    }
}