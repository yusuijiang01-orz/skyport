float4 _ReliefDistricts;
bool ReliefLit(float3 local){
 float lit=local.z < -60 ? _ReliefDistricts.x : local.x < -20 ? _ReliefDistricts.z : local.z < 0 ? _ReliefDistricts.y : _ReliefDistricts.w;
 return lit>.5;
}
