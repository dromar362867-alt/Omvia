using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The approved Brand-M11 sheets, embedded as they were delivered. Each one is cropped and
// lifted off its black matte once, so the real artwork can sit on any ink surface.
static class Art {
    const double Sheet=1254;
    static readonly Dictionary<string,BitmapSource> cache=new();
    // Idle and active share one crop, so crossfading them never moves the ribbon.
    public static BitmapSource Idle=>Cut("idle.png",204,180,830,830);
    public static BitmapSource Active=>Cut("active.png",204,180,830,830);
    public static BitmapSource Wordmark=>Cut("wordmark-middle-B.png",414,508,732,192);
    static BitmapSource Cut(string file,double x,double y,double w,double h){
        if(cache.TryGetValue(file,out var ready))return ready;
        var sheet=new BitmapImage();
        sheet.BeginInit();
        sheet.UriSource=new Uri("pack://application:,,,/"+file);
        sheet.DecodePixelWidth=1000;
        sheet.CacheOption=BitmapCacheOption.OnLoad;
        sheet.EndInit();
        double scale=sheet.PixelWidth/Sheet;
        int Px(double value)=>(int)Math.Round(value*scale);
        var crop=new FormatConvertedBitmap(new CroppedBitmap(sheet,new Int32Rect(Px(x),Px(y),Px(w),Px(h))),PixelFormats.Bgra32,null,0);
        int width=crop.PixelWidth,height=crop.PixelHeight,stride=width*4;
        var pixels=new byte[stride*height];
        crop.CopyPixels(pixels,stride,0);
        const int matte=9; // The sheets are near black, not pure black.
        for(int i=0;i<pixels.Length;i+=4){
            int peak=Math.Max(pixels[i],Math.Max(pixels[i+1],pixels[i+2]));
            if(peak<=matte){pixels[i]=pixels[i+1]=pixels[i+2]=pixels[i+3]=0;continue;}
            for(int c=0;c<3;c++)pixels[i+c]=(byte)(pixels[i+c]*255/peak);
            pixels[i+3]=(byte)((peak-matte)*255/(255-matte));
        }
        var art=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,stride);
        art.Freeze();
        return cache[file]=art;
    }
}
