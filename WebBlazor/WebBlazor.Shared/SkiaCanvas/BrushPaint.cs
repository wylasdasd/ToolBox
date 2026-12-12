using SkiaSharp;

namespace WebBlazor.Shared.SkiaCanvas
{
    public class BrushPaint
    {
        public SKPaint paint;

        public BrushPaint(SKPaint _paint)
        {
            paint = _paint;
        }

        ~BrushPaint()
        {
            paint.Dispose();
        }

        /// <summary>
        /// 可自定义所有属性的画笔
        /// </summary>
        /// <param name="color">画笔颜色</param>
        /// <param name="style">画笔样式 (填充、描边、填充并描边)</param>
        /// <param name="strokeWidth">描边宽度</param>
        /// <param name="isAntialias">是否抗锯齿</param>
        /// <param name="cap">线帽样式 (用于线段端点)</param>
        /// <param name="join">线连接样式 (用于线段连接点)</param>
        /// <returns>配置好的 SKPaint 对象</returns>
        public SKPaint SetPaint(
            SKColor color,
            float strokeWidth = 1f,
            SKPaintStyle style = SKPaintStyle.Fill,

            bool isAntialias = true, // 默认开启抗锯齿以获得更好的视觉效果
            SKStrokeCap cap = SKStrokeCap.Butt,
            SKStrokeJoin join = SKStrokeJoin.Miter

            )
        {
            // 每次调用时，最好创建一个新的SKPaint实例或重置现有实例，
            // 以避免在不同方法调用之间共享同一个SKPaint对象导致的问题。
            // 或者，您可以在构造函数中初始化一次，然后每个方法都修改它的属性并返回。
            // 为了方便演示，这里我们假设paint是可以在方法中被重置并返回的。
            // 在实际应用中，如果每个笔刷都需要独立存在，您可能需要为每个笔刷创建新的SKPaint。

            paint.Reset(); // 重置画笔到默认状态，确保每次都是干净的设置
            paint.Color = color;
            paint.Style = style;
            paint.StrokeWidth = strokeWidth;
            paint.IsAntialias = isAntialias;
            paint.StrokeCap = cap;
            paint.StrokeJoin = join;

            return paint;
        }

        /// 下面是常用笔刷

        /// <summary>
        /// 默认描边画笔 (蓝色, 1px, 抗锯齿)
        /// </summary>
        public SKPaint DefaultStroke()
        {
            paint.Reset(); // 重置画笔
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = SKColors.Blue;
            paint.StrokeWidth = 1f;
            paint.IsAntialias = true;
            return paint;
        }

        /// <summary>
        /// 默认填充画笔 (黑色, 抗锯齿)
        /// </summary>
        public SKPaint DefaultFill()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Fill;
            paint.Color = SKColors.Black;
            paint.IsAntialias = true;
            return paint;
        }

        /// <summary>
        /// 红色粗描边画笔 (红色, 3px, 抗锯齿)
        /// </summary>
        public SKPaint RedBoldStroke()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = SKColors.Red;
            paint.StrokeWidth = 3f;
            paint.IsAntialias = true;
            return paint;
        }

        /// <summary>
        /// 绿色填充画笔 (绿色, 抗锯齿)
        /// </summary>
        public SKPaint GreenFill()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Fill;
            paint.Color = SKColors.Green;
            paint.IsAntialias = true;
            return paint;
        }

        /// <summary>
        /// 虚线画笔 (蓝色, 2px, 抗锯齿, 圆头)
        /// </summary>
        public SKPaint DashedLine()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = SKColors.Blue;
            paint.StrokeWidth = 2f;
            paint.IsAntialias = true;
            paint.PathEffect = SKPathEffect.CreateDash(new float[] { 10f, 10f }, 0f); // 10px 实线, 10px 虚线
            paint.StrokeCap = SKStrokeCap.Round;
            return paint;
        }

        /// <summary>
        /// 半透明黑色填充画笔 (半透明黑, 抗锯齿)
        /// </summary>
        public SKPaint TransparentBlackFill()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Fill;
            paint.Color = SKColors.Black.WithAlpha(128); // 50% 透明度
            paint.IsAntialias = true;
            return paint;
        }

        /// <summary>
        /// 粗圆点虚线画笔 (紫色, 4px, 抗锯齿, 圆头)
        /// </summary>
        public SKPaint DottedLine()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = SKColors.Purple;
            paint.StrokeWidth = 4f;
            paint.IsAntialias = true;
            paint.PathEffect = SKPathEffect.CreateDash(new float[] { 0.1f, 8f }, 0f); // 模拟圆点
            paint.StrokeCap = SKStrokeCap.Round;
            return paint;
        }

        /// <summary>
        /// 灰色描边画笔，带有圆角连接 (灰色, 2px, 抗锯齿, 圆角连接)
        /// </summary>
        public SKPaint GrayRoundedStroke()
        {
            paint.Reset();
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = SKColors.DarkGray;
            paint.StrokeWidth = 2f;
            paint.IsAntialias = true;
            paint.StrokeJoin = SKStrokeJoin.Round; // 圆角连接
            return paint;
        }
    }
}