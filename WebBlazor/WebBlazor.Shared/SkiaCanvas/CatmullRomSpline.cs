using SkiaSharp;

namespace WebBlazor.Shared.SkiaCanvas
{
    public class CatmullRomSpline
    {

        public SKPath CreateCatmullRomSplinePath(List<SKPoint> points, float tension = 0.0f)
        {
            if (points == null || points.Count < 2)
            {
                throw new Exception("至少需要两个点来绘制曲线");
            }

            SKPath path = new SKPath();
            path.MoveTo(points[0]); // 曲线从第一个点开始


            // 对于第一个段 (从 points[0] 到 points[1])
            // 虚拟 P0 = points[0]
            // 真实 P1 = points[0]
            // 真实 P2 = points[1]
            // P3 = points[2] 或 points[1] (如果只有两个点)
            SKPoint p0_seg1 = points[0];
            SKPoint p1_seg1 = points[0]; 
            SKPoint p2_seg1 = points[1]; 
            SKPoint p3_seg1 = (points.Count > 2) ? points[2] : points[1];

            // 计算第一段的控制点
            SKPoint cp1_seg1 = new SKPoint(p1_seg1.X + (p2_seg1.X - p0_seg1.X) / 6.0f, p1_seg1.Y + (p2_seg1.Y - p0_seg1.Y) / 6.0f);
            SKPoint cp2_seg1 = new SKPoint(p2_seg1.X - (p3_seg1.X - p1_seg1.X) / 6.0f, p2_seg1.Y - (p3_seg1.Y - p1_seg1.X) / 6.0f);

            // 应用张力
            cp1_seg1.X = p1_seg1.X + (cp1_seg1.X - p1_seg1.X) * (1f - tension);
            cp1_seg1.Y = p1_seg1.Y + (cp1_seg1.Y - p1_seg1.Y) * (1f - tension);
            cp2_seg1.X = p2_seg1.X + (cp2_seg1.X - p2_seg1.X) * (1f - tension);
            cp2_seg1.Y = p2_seg1.Y + (cp2_seg1.Y - p2_seg1.Y) * (1f - tension);

            path.CubicTo(cp1_seg1, cp2_seg1, points[1]); // 添加第一个贝塞尔曲线段

            // 循环处理中间段 (从 points[1] 到 points[points.Length - 2])
            for (int i = 1; i < points.Count - 1; i++)
            {
                SKPoint p0 = points[i - 1]; // 前一个点
                SKPoint p1 = points[i];     // 当前点 (起始点)
                SKPoint p2 = points[i + 1]; // 下一个点 (结束点)
                SKPoint p3 = (i + 2 < points.Count) ? points[i + 2] : points[i + 1]; // 再下一个点 (或结束点)

                // 计算控制点 (Catmull-Rom 的关键)
                // Ctl1 = P1 + (P2 - P0) / 6
                // Ctl2 = P2 - (P3 - P1) / 6
                SKPoint controlPoint1 = new SKPoint(p1.X + (p2.X - p0.X) / 6.0f, p1.Y + (p2.Y - p0.Y) / 6.0f);
                SKPoint controlPoint2 = new SKPoint(p2.X - (p3.X - p1.X) / 6.0f, p2.Y - (p3.Y - p1.Y) / 6.0f);

                // 应用张力 (如果你想控制曲线的“紧绷度”)
                controlPoint1.X = p1.X + (controlPoint1.X - p1.X) * (1f - tension);
                controlPoint1.Y = p1.Y + (controlPoint1.Y - p1.Y) * (1f - tension);
                controlPoint2.X = p2.X + (controlPoint2.X - p2.X) * (1f - tension);
                controlPoint2.Y = p2.Y + (controlPoint2.Y - p2.Y) * (1f - tension);

                path.CubicTo(controlPoint1, controlPoint2, p2);
            }

            return path;
        }
    }
}