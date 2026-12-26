namespace RecoilProbe {
 internal static class WeaponVariant {
  internal static string DisplayName(GameIdentity identity) {
   if(identity.ItemDefinitionIndex==60&&identity.SilencerOn.HasValue)
    return identity.SilencerOn.Value?"M4A1-S · Silencer on":"M4A1-S · Silencer off";
   return identity.WeaponName;
  }
  internal static string DisplayName(WeaponSnapshot data) {
   if(data.Native!=null&&data.Native.ItemDefinitionIndex==60) {
    if(data.Native.Mode==0)return "M4A1-S · Silencer off";
    if(data.Native.Mode==1)return "M4A1-S · Silencer on";
   }
   return data.Weapon;
  }
  internal static bool MatchesAmc(string name,GameIdentity identity) {
   if(name==identity.WeaponName)return true;
   if(identity.ItemDefinitionIndex!=60||identity.WeaponName!="M4A1_S"||!identity.SilencerOn.HasValue)return false;
   return identity.SilencerOn.Value?
    (name=="M4A1_S_SILENCER_ON" || name=="M4A1_S_CON_SILENZIATORE"):
    (name=="M4A1_S_SILENCER_OFF" || name=="M4A1_S_SENZA_SILENZIATORE");
  }
  internal static string ExportName(WeaponSnapshot data) {
   if(data.Native!=null&&data.Native.ItemDefinitionIndex==60) {
    if(data.Native.Mode==0)return "M4A1_S_SILENCER_OFF";
    if(data.Native.Mode==1)return "M4A1_S_SILENCER_ON";
   }
   return data.Weapon;
  }
 }
}
