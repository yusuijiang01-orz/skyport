// Deterministic, bounded FX settings for valid game hit events only.
public static class ImpactProfiles {
 public static int Count(int stage,bool armored)=>armored?11:stage>=3?16:stage==2?10:7;
 public static float Lifetime(int stage,bool armored)=>armored?.23f:stage>=3?.29f:.19f;
 public static float Spread(int stage,bool armored)=>armored?3.8f:stage>=3?5.1f:3.0f;
 public static float CameraKick(int stage,bool armored)=>armored?.025f:stage>=3?.075f:.037f;
}
