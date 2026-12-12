using MathNet.Numerics.Interpolation;
using SkiaSharp;

namespace WebBlazor.Shared.SkiaCanvas;

public class LogicCavans
{
    public LogicCavans()
    {
    }

    /// <summary>
    /// 画布长宽
    /// </summary>
    public Vector2 WidthAndHeight { get; set; }

    /// <summary>
    /// cavan 本质是由很多个小的像素点组成的，绘画实际点和单元格需要做转换
    /// </summary>
    public System.Numerics.Vector2 UnitXY { get; set; }

    /// <summary>
    /// 偏移量（x，y）
    /// </summary>
    public System.Numerics.Vector2 OffsetUnitXY { get; set; }

    /// <summary>
    /// 直角坐标系里面的单元格
    /// </summary>
    public System.Numerics.Vector2 LogicUnitXY { get; set; }

    /// <summary>
    /// 偏移量（x，y）
    /// </summary>
    public System.Numerics.Vector2 OffsetLogicUnitXY { get; set; }

    /// <summary>
    /// 原点
    /// </summary>
    public System.Numerics.Vector2 Origin { get; set; }

    private void 画颜色方块()
    {
        var randColor = ColorGenerator.GenerateRandomHexColor();
        var imageInfo = new SKImageInfo(
        width: WidthAndHeight.X,
        height: WidthAndHeight.Y,
        colorType: SKColorType.Rgba8888,
        alphaType: SKAlphaType.Premul
        );
        var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;

        // 1. 清空画布 (可选，根据需要决定是否保留之前的绘制内容)
        canvas.Clear(SKColors.White); // 例如清空为白色
        var lineColor = SKColor.Parse("#FFF");
        var linePaint = new SKPaint
        {
            Color = lineColor,
            StrokeWidth = 1,
            IsAntialias = false,
            Style = SKPaintStyle.Fill
        };

        var linePaint2 = new SKPaint
        {
            Color = new SKColor(red: 255, green: 0, blue: 0, alpha: 0),
            StrokeWidth = 1,
            IsAntialias = false,
            Style = SKPaintStyle.Fill,
        };

        // 2. 定义正方形的位置和大小
        // 创建一个 SKRect 对象，参数依次是：左上角x坐标，左上角y坐标，宽度，高度
        SKRect squareRect = new SKRect(100, 100, 200, 200); // 例如，在 (100, 100) 处绘制一个 100x100 的正方形

        // 3. 创建并配置一个 SKPaint 对象用于填充
        using (SKPaint paint = new SKPaint())
        {
            // 设置绘制样式为填充
            paint.Style = SKPaintStyle.Fill;

            // 设置填充颜色为绿色
            paint.Color = SKColors.Green;

            // 抗锯齿，让边缘更平滑 (可选，但推荐用于图形)
            paint.IsAntialias = true;

            // 4. 在画布上绘制并填充正方形
            canvas.DrawRect(squareRect, paint);
        } // using 语句确保 SKPaint 对象在使用后被正确释放

        canvas.DrawLine(0, 0, imageInfo.Width, imageInfo.Height, linePaint);
        canvas.DrawRect(0, 0, imageInfo.Width, imageInfo.Height, linePaint2);

        using (SKImage image = surface.Snapshot())
        using (SKData data = image.Encode())
        using (System.IO.MemoryStream mStream = new System.IO.MemoryStream(data.ToArray()))
        {
            mStream.Position = 0; // 确保流的起始位置
            SKData skData = SKData.Create(mStream);
            // 从 SKData 解码创建 SKBitmap
            //skBitmap = SKBitmap.Decode(skData);
        }
    }
}

public class LineHelps
{
    /// <summary>
    ///  返回插值三次样条插值对象
    /// </summary>
    /// <param name="allPoints"></param>
    public CubicSpline GetCubicSpline(System.Numerics.Vector2[] allPoints)
    {
        var xdata = allPoints.Select(it => Convert.ToDouble(it.X)).ToArray();
        var ydata = allPoints.Select(it => Convert.ToDouble(it.Y)).ToArray();
        CubicSpline cubicSpline = CubicSpline.InterpolateAkimaSorted(xdata, ydata);
        return cubicSpline;
    }

    /// <summary>
    ///  获取指定x 集合的对应y 的插值对象
    /// </summary>
    /// <param name="allPoints"></param>
    public System.Numerics.Vector2[] GetVector2s(CubicSpline cubicSpline, double[] xs)
    {
        System.Numerics.Vector2[] arr = new System.Numerics.Vector2[xs.Length];
        int i = 0;
        foreach (var item in xs)
        {
            ///这里float 有精度损失
            arr[i] = new System.Numerics.Vector2((float)item, (float)cubicSpline.Interpolate(item));
            i++;
        }

        return arr;
    }
}

public struct Vector2
{
    public int X;
    public int Y;
}

public class ColorGenerator
{
    private static Random random = new Random();

    /// <summary>
    /// 生成一个随机的十六进制颜色值 (格式: #RRGGBB)。
    /// </summary>
    /// <returns>表示随机颜色的十六进制字符串。</returns>
    /// <param name="isSmall">是否小写</param>
    /// <returns></returns>
    public static string GenerateRandomHexColor(bool isSmall = false)
    {
        // 生成 RGB 三个颜色分量的随机值 (0-255)
        int r = random.Next(0, 256); // Next(minValue, maxValue) 返回小于 maxValue 的数
        int g = random.Next(0, 256);
        int b = random.Next(0, 256);
        // 将 RGB 分量转换为两位的十六进制字符串，并拼接
        // "X2" 格式说明符表示转换为大写十六进制，并至少保证两位，不足两位前面补0
        if (isSmall)
            return $"#{r:X2}{g:X2}{b:X2}";
        else
            // 如果需要小写十六进制，使用 "x2"
            return $"#{r:x2}{g:x2}{b:x2}";
    }
}