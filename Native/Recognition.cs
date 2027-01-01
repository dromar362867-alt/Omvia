using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

// Local only: nothing here writes, logs or sends pixels or text.
static partial class RegionAnalysis {
    const int MaxText=400;
    public static async Task<string> Recognize(BitmapSource frame,Int32Rect crop){
        Validate(frame,crop);
        if(Flat(frame,crop))throw new Exception("Selected area is blank.");
        string text="",problem="";
        try{
            var engine=OcrEngine.TryCreateFromUserProfileLanguages();
            if(engine==null)problem="Text recognition is not installed for your Windows languages.";
            else if(Math.Max(crop.Width,crop.Height)>OcrEngine.MaxImageDimension)problem="Choose a smaller crop.";
            else{
                int stride=crop.Width*4;
                var pixels=new byte[stride*crop.Height];
                new FormatConvertedBitmap(new CroppedBitmap(frame,crop),PixelFormats.Bgra32,null,0).CopyPixels(pixels,stride,0);
                using var bitmap=SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(),BitmapPixelFormat.Bgra8,crop.Width,crop.Height);
                var result=await engine.RecognizeAsync(bitmap);
                text=string.Join(" ",result.Lines.Select(line=>line.Text)).Trim();
            }
        }catch(Exception){problem="Local text recognition failed.";}
        if(problem.Length>0)throw new Exception(problem);
        if(text.Length==0)throw new Exception("No readable text found.");
        if(text.Length>MaxText)throw new Exception("Too much text. Choose a smaller crop.");
        if(text.EnumerateRunes().Any(Unsafe))throw new Exception("Recognized text is not safe to use.");
        return text;
    }

    // EnumerateRunes turns broken surrogates into ReplacementChar. Format covers hidden and bidi override characters.
    static bool Unsafe(Rune rune)=>rune==Rune.ReplacementChar||Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
        or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

}
