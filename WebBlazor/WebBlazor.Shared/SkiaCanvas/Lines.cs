using MathNet.Numerics.Interpolation;
using SkiaSharp;

namespace WebBlazor.Shared.SkiaCanvas;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public class Lines
{
    public SKBitmap skBitmap;

    public Lines()
    {
    }

    private void Line_直线(float x = 0, float y = 0)
    {
        //gr.Children.Clear();
        var imageInfo = new SKImageInfo(
        width: 1000,
        height: 1000,
        colorType: SKColorType.Rgba8888,
        alphaType: SKAlphaType.Premul);
        var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;
        canvas.Clear(SKColor.Parse("#000"));
        var lineColor = SKColor.Parse("#FFF");
        var linePaint = new SKPaint
        {
            Color = lineColor,
            StrokeWidth = 1,
            IsAntialias = false,
            Style = SKPaintStyle.Fill
        };
        var lineColor1 = new SKColor(
        red: 255,
        green: 0,
        blue: 0,
        alpha: 0);
        var linePaint2 = new SKPaint
        {
            Color = lineColor1,
            StrokeWidth = 1,
            IsAntialias = false,
            Style = SKPaintStyle.Fill,
        };
        var rand = new Random();
        float x0 = x, y0 = y, x1 = x, y1 = y;
        int count = 100;

        for (int i = 0; i < count; i++)
        {
            if (i == count - 1)
            {
                x0 = x1;
                y0 = y1;
                x1 = imageInfo.Width;
                y1 = imageInfo.Height;
            }
            else
            {
                x0 = x1;
                y0 = y1;
                x1 = rand.Next((int)x0, imageInfo.Width);
                y1 = rand.Next((int)y0, imageInfo.Height);
            }
            canvas.DrawLine(x0, y0, x1, y1, linePaint);
        }

        canvas.DrawLine(0, 0, imageInfo.Width, imageInfo.Height, linePaint);
        canvas.DrawRect(0, 0, imageInfo.Width, imageInfo.Height, linePaint2);
        //var rand = new Random();
        //int lineCount = 1000;
        //for (int i = 0; i < lineCount; i++)
        //{
        //    float lineWidth = rand.Next(1, 10);
        //    var lineColor = new SKColor(
        //            red: (byte)rand.Next(255),
        //            green: (byte)rand.Next(255),
        //            blue: (byte)rand.Next(255),
        //            alpha: (byte)rand.Next(255));
        //    var linePaint = new SKPaint
        //    {
        //        Color = lineColor,
        //        StrokeWidth = lineWidth,
        //        IsAntialias = true,
        //        Style = SKPaintStyle.Stroke
        //    };
        //    int x1 = rand.Next(imageInfo.Width);
        //    int y1 = rand.Next(imageInfo.Height);
        //    int x2 = rand.Next(imageInfo.Width);
        //    int y2 = rand.Next(imageInfo.Height);
        //    canvas.DrawLine(x1, y1, x2, y2, linePaint);
        //}

        using (SKImage image = surface.Snapshot())
        using (SKData data = image.Encode())
        using (System.IO.MemoryStream mStream = new System.IO.MemoryStream(data.ToArray()))
        {
            mStream.Position = 0; // 确保流的起始位置
            SKData skData = SKData.Create(mStream);
            // 从 SKData 解码创建 SKBitmap
            skBitmap = SKBitmap.Decode(skData);
        }
    }

    /// <summary>
    /// a=ax+bx2+cx3; 三次样条（cubic spline）插值
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    private SKSurface Line_曲线(float x = 0, float y = 0)
    {
        //gr.Children.Clear();
        var imageInfo = new SKImageInfo(
        width: 800,
        height: 800,
        colorType: SKColorType.Rgba8888,

        alphaType: SKAlphaType.Premul);
        var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;

        canvas.Clear(SKColor.Parse("#FFFFFF"));
        //SKMatrix sKMatrix = new SKMatrix();
        //canvas.SetMatrix(1);
        //canvas.auto
        //canvas.Scale(0.5f, -0.5f, 500, 500);
        //canvas.Scale(1, -1);
        var lineColor = SKColor.Parse("#000000");
        var linePaint = new SKPaint
        {
            Color = lineColor,
            StrokeWidth = 1,
            IsAntialias = true,
            //IsDither =true,
            Style = SKPaintStyle.Fill
        };
        linePaint.StrokeJoin = SKStrokeJoin.Bevel;
        //var linePaint2 = new SKPaint
        //{
        //    Color = ,
        //    StrokeWidth = 1,
        //    IsAntialias = false,
        //    Style = SKPaintStyle.Fill
        //};
        var pointSKPaint = new SKPaint
        {
            Color = SKColor.Parse("#70ff6c"),
            StrokeWidth = 3,
            IsAntialias = true,
            IsDither = true,
            Style = SKPaintStyle.StrokeAndFill,
        };

        var linePaint3 = new SKPaint
        {
            Color = SKColor.Parse("#ff2115"),
            StrokeWidth = 5,
            IsAntialias = true,
            IsDither = true,
            Style = SKPaintStyle.StrokeAndFill,
        };
        var rand = new Random();
        double x0 = x, y0 = y, x1 = x, y1 = y;
        int count = 10;

        List<KeyValuePair<double, double>> SavePos = new();
        SavePos.Add(new KeyValuePair<double, double>(x0, y0));
        for (int i = 0; i < count; i++)
        {
            x0 = x1;
            y0 = y1;
            //x1 = rand.Next((int)x0, imageInfo.Width);
            x1 = x0 + 30;
            if (i == 7)
                y1 = -rand.Next(0, imageInfo.Height);
            else
                y1 = rand.Next(0, imageInfo.Height);

            SavePos.Add(new KeyValuePair<double, double>(x1, y1));
        }
        SavePos.Add(new KeyValuePair<double, double>(imageInfo.Width, 0));

        int bcount = 100;

        var xdata = SavePos.Select(item => item.Key).ToArray();
        var ydata = SavePos.Select(item => item.Value).ToArray();
        var cubicSpline = CubicSpline.InterpolateAkimaSorted(xdata, ydata);
        //SKCanvas canvas1 = new SKCanvas();
        canvas.Scale(0.5f, -0.5f, imageInfo.Width / 2, imageInfo.Height / 2);
        List<KeyValuePair<double, double>> SavePosNew = new();
        for (var j = 0; j < SavePos.Count - 1; j++)
        {
            SavePosNew.Add(SavePos[j]);

            var c1 = (SavePos[j + 1].Key - SavePos[j].Key) / bcount;
            var item = SavePos[j];
            for (int b = 1; b < bcount - 1; b++)
            {
                var d1 = c1 * b;
                SavePosNew.Add(new KeyValuePair<double, double>(SavePos[j].Key + d1, cubicSpline.Interpolate(SavePos[j].Key + d1)));
            }
        }
        SavePosNew.Add(SavePos.Last());

        for (var j = 0; j < SavePos.Count - 1; j++)
        {
            canvas.DrawLine((float)SavePos[j].Key, (float)SavePos[j].Value, (float)SavePos[j + 1].Key, (float)SavePos[j + 1].Value, linePaint);
        }

        for (var j = 0; j < SavePosNew.Count - 1; j++)
        {
            canvas.DrawLine((float)SavePosNew[j].Key, (float)SavePosNew[j].Value, (float)SavePosNew[j + 1].Key, (float)SavePosNew[j + 1].Value, linePaint3);
        }
        SKPoint[] skArray = new SKPoint[SavePos.Count];
        for (var j = 0; j < SavePos.Count; j++)
        {
            //SKPoint sk = new SKPoint();
            skArray[j].X = (float)SavePos[j].Key;
            skArray[j].Y = (float)SavePos[j].Value;
            //skArray[j].X(sk);
        }

        canvas.DrawPoints(SKPointMode.Points, skArray, pointSKPaint);
        canvas.DrawLine(-100000000000, imageInfo.Height / 2, 100000000000, imageInfo.Height / 2, linePaint);
        canvas.DrawLine(0, 0, 0, imageInfo.Height, linePaint);
        canvas.DrawLine(0, 0, imageInfo.Width, 0, linePaint);
        canvas.DrawLine(imageInfo.Width, imageInfo.Height, imageInfo.Width, 0, linePaint);
        canvas.DrawLine(imageInfo.Width, imageInfo.Height, 0, imageInfo.Height, linePaint);

        using (SKImage image = surface.Snapshot())
        {
            using (SKData data = image.Encode(SKEncodedImageFormat.Png, 100))
            using (System.IO.MemoryStream mStream = new System.IO.MemoryStream(data.ToArray()))
            {
                mStream.Position = 0; // 确保流的起始位置
                SKData skData = SKData.Create(mStream);
                // 从 SKData 解码创建 SKBitmap
                skBitmap = SKBitmap.Decode(skData);
            }
        }

        return surface;
    }
}