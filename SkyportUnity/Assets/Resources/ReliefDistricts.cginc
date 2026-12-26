float _ReliefDistricts;
bool ReliefLit(float3 local){
 float zone=local.z < -60 ? 1 : local.x < -20 ? 3 : local.z < 0 ? 2 : 4;
 return zone<=_ReliefDistricts;
}
