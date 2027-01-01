using System;
using static Win;

readonly struct Motion {
    readonly Pt start,end;
    readonly double dx,dy,bendX,bendY;
    public readonly double Duration;
    public Motion(Pt start,Pt end){
        this.start=start;this.end=end;
        dx=end.X-start.X;dy=end.Y-start.Y;
        double distance=double.Hypot(dx,dy);
        Duration=Math.Clamp(155+19.5*Math.Sqrt(distance),100,1080);
        // A shallow bend perpendicular to the route. Short moves stay straight.
        double bend=Math.Clamp((distance-65)*.085,0,58)/Math.Max(distance,1);
        bendX=dy*bend;
        bendY=-dx*bend;
    }
    public Pt At(double t){
        if(t>=1)return end;
        if(t<=0)return start;
        double u=t*t*t*(10+t*(-15+6*t));
        double arc=4*u*(1-u)*(1.1-.2*u);
        return new Pt((int)Math.Round(start.X+dx*u+bendX*arc),
                      (int)Math.Round(start.Y+dy*u+bendY*arc));
    }
}

// Limit the Windows timer request to visible motion and typing. Restore
// the previous resolution even when focus changes or the session stops.
sealed class FrameTimer:IDisposable {
    [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    readonly bool requested=timeBeginPeriod(1)==0;
    public void Dispose(){if(requested)timeEndPeriod(1);}
}
