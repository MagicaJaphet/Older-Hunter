using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OlderHunter;

internal class ModHooks
{
	internal static void ApplyHunterExpansionHooks()
	{
		List<Type> HunterExpansionTypes = [.. typeof(HunterExpansion.DaddyLongLegsHooks).Assembly.GetTypes()];
		
		_ = new ILHook(HunterExpansionTypes.Find(type => type.Name == "SLOracleBehaviorHooks").GetMethod("MoonConversation_ctor", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static), (il) =>
		{
			try
			{
				ILCursor c = new(il);

				c.GotoNext(MoveType.After, x => x.MatchLdstr("SL_AI"), x => x.MatchCallOrCallvirt(out _));

				c.Emit(OpCodes.Ldarg_3);
				static bool IsMD(bool isSL, SLOracleBehaviorHasMark self)
				{
					return isSL || self.oracle.room.world.name == "MD";
				}
				c.EmitDelegate(IsMD);

				Plugin.Logger.LogInfo($"Loaded IL hook for HunterExpansion.SLOracleBehaviorHooks.MoonConversation_ctor");
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogException(ex);
			}
		});

		_ = new ILHook(HunterExpansionTypes.Find(type => type.Name == "SLOracleBehaviorHooks").GetMethod("SLOracleBehaviorHasMark_Update", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static), (il) =>
		{
			try
			{
				ILCursor c = new(il);

				c.GotoNext(MoveType.After, x => x.MatchLdcR4(1), x => x.MatchCallOrCallvirt(out _), x => x.MatchCallOrCallvirt(out _), x => x.MatchCallOrCallvirt(out _));

				c.Emit(OpCodes.Ldarg_1);
				static Vector2 AccountForZeroG(Vector2 velocity, SLOracleBehaviorHasMark self)
				{
					return 1f * new Vector2(0f, self.oracle.room.gravity);
				}
				c.EmitDelegate(AccountForZeroG);

				Plugin.Logger.LogInfo($"Loaded IL hook for HunterExpansion.SLOracleBehaviorHooks.SLOracleBehaviorHasMark_Update");
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogException(ex);
			}
		});
	}
}