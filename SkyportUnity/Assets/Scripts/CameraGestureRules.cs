using System;
// Camera-only math; keeps locomotion yaw independent from lens pitch and zoom.
public static class CameraGestureRules {
 public const float Deadzone=16f, HorizontalRate=.21f, VerticalRate=.16f, MinFov=30f,MaxFov=75f;
 public static float DragFraction(float x,float y){double len=Math.Sqrt(x*x+y*y);return len<=Deadzone?0f:(float)(1-Deadzone/len);}
 public static float Pitch(float current,float vertical)=>Math.Max(-22f,Math.Min(35f,current-vertical*VerticalRate));
 public static float ConfinedPitch(float current)=>Math.Max(-12f,Math.Min(20f,current));
 // Pinch ratio >1 (fingers spread) narrows the lens; <1 widens it.
 public static float PinchFov(float current,float ratio){if(float.IsNaN(ratio)||float.IsInfinity(ratio)||ratio<=0)return current;double prev=Math.Max(MinFov,Math.Min(MaxFov,current))*Math.PI/360;double safe=Math.Max(.55,Math.Min(1.8,ratio));return Math.Max(MinFov,Math.Min(MaxFov,(float)(2*Math.Atan(Math.Tan(prev)/safe)*180/Math.PI)));}
}
