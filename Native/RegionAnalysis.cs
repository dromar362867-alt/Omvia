using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Local only: nothing here writes, logs or sends pixels or text.
static partial class RegionAnalysis {
    const int Threshold=12;

    public static string Compare(BitmapSource a,BitmapSource b,Int32Rect crop){
        Validate(a,crop);Validate(b,crop);
        if(a.PixelWidth!=b.PixelWidth||a.PixelHeight!=b.PixelHeight)
            throw new Exception("Window size changed. Select the area again.");
        if(Flat(a,crop)||Flat(b,crop))throw new Exception("Selected area is blank.");
        int stride=crop.Width*3,changed=0;
        byte[] before=new byte[stride*crop.Height],after=new byte[stride*crop.Height];
        a.CopyPixels(crop,before,stride,0);
        b.CopyPixels(crop,after,stride,0);
        for(int i=0;i<before.Length;i+=3)
            if(Math.Abs(before[i]-after[i])>Threshold||Math.Abs(before[i+1]-after[i+1])>Threshold
                ||Math.Abs(before[i+2]-after[i+2])>Threshold)changed++;
        return string.Create(CultureInfo.InvariantCulture,$"{changed} of {crop.Width*crop.Height} pixels changed.");
    }

    public static void CheckFrame(BitmapSource frame,Int32Rect crop){
        Validate(frame,crop);
        if(Flat(frame,crop))throw new Exception("Selected area is blank.");
    }

    static void Validate(BitmapSource frame,Int32Rect crop){
        if(frame==null||!frame.IsFrozen||frame.Format!=PixelFormats.Bgr24)throw new Exception("Window preview unsupported.");
        if(crop.X<0||crop.Y<0||crop.Width<8||crop.Height<8||crop.Width>frame.PixelWidth-crop.X||crop.Height>frame.PixelHeight-crop.Y)
            throw new Exception("Select the area again.");
        if((long)crop.Width*crop.Height>2000000)throw new Exception("Choose a smaller crop.");
    }

    static bool Flat(BitmapSource frame,Int32Rect area){
        var row=new byte[area.Width*3];
        var first=new byte[3];
        for(int y=0;y<area.Height;y++){
            frame.CopyPixels(new Int32Rect(area.X,area.Y+y,area.Width,1),row,row.Length,0);
            if(y==0)Array.Copy(row,first,3);
            for(int i=0;i<row.Length;i++)if(row[i]!=first[i%3])return false;
        }
        return true;
    }
}
