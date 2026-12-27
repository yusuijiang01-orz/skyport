using System;
static void Check(bool test,string name){if(!test)throw new Exception(name);}
int checks=0;
void Test(bool b,string n){Check(b,n);checks++;}
Test(CameraGestureRules.DragFraction(6,0)==0,"horizontal dead zone");
Test(CameraGestureRules.DragFraction(0,6)==0,"vertical dead zone");
Test(Math.Abs(116*CameraGestureRules.DragFraction(116,0)*CameraGestureRules.HorizontalRate-21)<.001f,"original horizontal sensitivity");
Test(Math.Abs(CameraGestureRules.Pitch(0,116*CameraGestureRules.DragFraction(0,116))+16)<.001f,"pure vertical pitch");
Test(CameraGestureRules.Pitch(34,-100)==35&&CameraGestureRules.Pitch(-21,100)==-22,"pitch limits");
Test(CameraGestureRules.ConfinedPitch(35)==20&&CameraGestureRules.ConfinedPitch(-22)==-12,"confined pitch limits");
float near=CameraGestureRules.PinchFov(48,1.35f),far=CameraGestureRules.PinchFov(near,.75f);
Test(near<48&&near>=30&&far>near&&far<=75,"reversible pinch");
Test(Math.Abs(CameraGestureRules.PinchFov(CameraGestureRules.PinchFov(48,1.2f),1/1.2f)-48)<.001f,"zoom inverse");
Test(CameraGestureRules.PinchFov(30,2)==30&&CameraGestureRules.PinchFov(75,.2f)==75,"zoom limits");
Test(CameraGestureRules.PinchFov(48,float.NaN)==48&&CameraGestureRules.PinchFov(48,0)==48,"bad spans ignored");
Console.WriteLine($"CAMERA_GESTURE_RULES_PASS {checks} assertions");
