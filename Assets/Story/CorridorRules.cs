using System;

// This clock only advances while the player can observe the interaction.
public sealed class CorridorRules
{
    public enum Motion { Clean, Inspect, Look, Yield, Stop, FacePlayer, ReadPaper, FaceBoard, Point }
    public const float GateZ=32.12f;
    public static bool Crossing(float x,float from,float to){
        return Math.Abs(x-16.2f)<2.6f&&((from<GateZ&&to>=GateZ)||(from>GateZ&&to<=GateZ));
    }
    public float Passing {get;private set;}=-1;
    public float Passage => Math.Max(0,Math.Min(1,(Passing-.65f)/5.6f));
    float wait,phase,idle;
    bool showing;
    public Motion Tick(float delta,bool nearby,bool seen,bool display,bool observing,bool reminder){
        float dt=Math.Max(0,Math.Min(delta,.1f));
        if(display&&!showing){phase=0;showing=true;}
        if(showing){
            phase+=dt;
            if(phase<.32f)return Motion.Stop;
            if(phase<.83f)return Motion.FacePlayer;
            if(phase<1.58f)return Motion.ReadPaper;
            if(phase<2.05f)return Motion.FaceBoard;
            if(display||phase<3.5f)return Motion.Point;
            showing=false;
        }
        if(observing)return Motion.FacePlayer;
        if(Passing<0&&nearby&&!seen)Passing=0;
        if(Passing>=0&&Passing<7.15f){Passing+=dt;return Motion.Yield;}
        if(reminder&&nearby&&wait<4.5f){wait+=dt;return Motion.Point;}
        idle=(idle+dt)%14f;
        if(idle>12.4f)return Motion.Look;
        if(idle>10.8f)return Motion.Inspect;
        return Motion.Clean;
    }
}
