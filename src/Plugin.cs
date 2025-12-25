using BepInEx;
using BepInEx.Logging;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MoreSlugcats;
using RWCustom;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Permissions;
using UnityEngine;
using static MonoMod.InlineRT.MonoModRule;

// Allows access to private members
#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace OlderHunter;

[BepInPlugin("OlderHunterTrimmed", "Older Hunter (Trimmed Down)", "0.99")]
sealed class Plugin : BaseUnityPlugin
{
    public static new ManualLogSource Logger;
    bool IsInit;
	private bool PreIsInit;
	private bool PostIsInit;

	public void OnEnable()
    {
        Logger = base.Logger;
		On.RainWorld.PreModsInit += RainWorld_PreModsInit;
        On.RainWorld.OnModsInit += OnModsInit;
		On.RainWorld.PostModsInit += RainWorld_PostModsInit;
    }

	private void RainWorld_PostModsInit(On.RainWorld.orig_PostModsInit orig, RainWorld self)
	{
		orig(self);

		if (PostIsInit) return;
		PostIsInit = true;

		try
		{
			if (ModManager.ActiveMods.Exists(mod => mod.id == "Quaeledy.hunterexpansion"))
				ModHooks.ApplyHunterExpansionHooks();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void RainWorld_PreModsInit(On.RainWorld.orig_PreModsInit orig, RainWorld self)
	{
		orig(self);

		if (PreIsInit) return;
		PreIsInit = true;

		try
		{
			IL.SLOracleBehavior.Update += SLOracleBehavior_Update1;
			IL.SLOracleBehaviorHasMark.Update += SLOracleBehaviorHasMark_Update;
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void SLOracleBehavior_Update1(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt(typeof(OracleBehavior).GetMethod(nameof(OracleBehavior.Update))));

			ILCursor jump = c.Clone();
			while (jump.TryGotoNext(x => x.MatchRet())) { }

			c.Emit(OpCodes.Ldarg_0);
			static bool SkipIfMD(SLOracleBehaviorHasMark self)
			{
				return self.oracle.room?.world.name == "MD";
			}
			c.EmitDelegate(SkipIfMD);
			c.Emit(OpCodes.Brtrue, jump.MarkLabel());
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void SLOracleBehaviorHasMark_Update(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt(typeof(SLOracleBehavior).GetMethod(nameof(SLOracleBehavior.Update))));

			ILCursor jump = c.Clone();
			while (jump.TryGotoNext(x => x.MatchRet())) { }

			c.Emit(OpCodes.Ldarg_0);
			static bool SkipIfMD(SLOracleBehaviorHasMark self)
			{
				return self.oracle.room?.world.name == "MD";
			}
			c.EmitDelegate(SkipIfMD);
			c.Emit(OpCodes.Brtrue, jump.MarkLabel());
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void OnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
    {
        orig(self);

        if (IsInit) return;
        IsInit = true;

		try
		{
			// Actual Oracle stuff
			//IL.Oracle.SetUpSwarmers += Oracle_SetUpSwarmers;
			On.Oracle.HitByWeapon += Oracle_HitByWeapon;
			On.SLOracleSwarmer.DrawSprites += SLOracleSwarmer_DrawSprites;
			On.OracleGraphics.Update += OracleGraphics_Update;
			On.SLOracleBehaviorHasMark.MoonConversation.AddEvents += MoonConversation_AddEvents;
			On.Oracle.Collide += Oracle_Collide;
			On.Oracle.GlowerEaten += Oracle_GlowerEaten;
			On.MoreSlugcats.OraclePanicDisplay.PanicIcon.DrawSprites += PanicIcon_DrawSprites;
			On.MoreSlugcats.OraclePanicDisplay.PanicIcon.InitiateSprites += PanicIcon_InitiateSprites;
			IL.Oracle.SetUpMarbles += Oracle_SetUpMarbles;
			On.Oracle.CreateMarble += Oracle_CreateMarble;
			IL.PebblesPearl.Update += PebblesPearl_Update;
			On.OracleGraphics.InitiateSprites += OracleGraphics_InitiateSprites;
			On.Oracle.OracleArm.Update += OracleArm_Update;
			On.Oracle.OracleArm.BaseDir += OracleArm_BaseDir;
			On.Oracle.OracleArm.OnFramePos += OracleArm_OnFramePos;
			On.OracleGraphics.DrawSprites += OracleGraphics_DrawSprites1;
			IL.OracleGraphics.DrawSprites += OracleGraphics_DrawSprites;
			On.Oracle.ctor += Oracle_ctor1;
			IL.Oracle.ctor += Oracle_ctor;
			IL.Oracle.ctor += AddDMILStuff;
			IL.Oracle.CreateMarble += AddDMILStuff;
			On.Room.ReadyForAI += Room_ReadyForAI;

			// Fix Inspectors defaulting to FP color
			On.MoreSlugcats.Inspector.InitiateGraphicsModule += Inspector_InitiateGraphicsModule;

			// Adds a glow to Hunter's NSH Swarmer
			On.PlayerGraphics.Update += PlayerGraphics_Update;
			On.NSHSwarmer.ctor += NSHSwarmer_ctor;
			On.NSHSwarmer.Update += NSHSwarmer_Update;
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void Oracle_HitByWeapon(On.Oracle.orig_HitByWeapon orig, Oracle self, Weapon weapon)
	{
		orig(self, weapon);

		if (self.oracleBehavior is MDOracleBehaviorHasMark behav)
		{
			behav.HitByWeapon(weapon);
		}
	}

	private void Oracle_SetUpSwarmers(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			c.GotoNext(x => x.MatchLdarg(0), x => x.MatchLdarg(0));

			static void Glowers(Oracle self)
			{
				if (self.room.world.name == "MD" && !SlugcatStats.AtOrBeforeTimeline(SlugcatStats.SlugcatToTimeline(self.room.game.StoryCharacter), SlugcatStats.Timeline.Red))
					(self.room.game.session as StoryGameSession).saveState.miscWorldSaveData.SLOracleState.neuronsLeft = 8;
			}
			c.Emit(OpCodes.Ldarg_0);
			c.EmitDelegate(Glowers);
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
		}
	}

	private void SLOracleSwarmer_DrawSprites(On.SLOracleSwarmer.orig_DrawSprites orig, SLOracleSwarmer self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
	{
		orig(self, sLeaser, rCam, timeStacker, camPos);

		if (rCam.room.world.name == "MD" && rCam.room.roomSettings.GetEffectAmount(RoomSettings.RoomEffect.Type.Darkness) > 0f)
		{
			sLeaser.sprites[0].scale = 1.5f * ((rCam.room.roomSettings.GetEffectAmount(RoomSettings.RoomEffect.Type.Darkness) * 3f) + 1f);
		}
	}

	private void OracleGraphics_Update(On.OracleGraphics.orig_Update orig, OracleGraphics self)
	{
		orig(self);

		if (self.oracle.Consious && self.oracle.room.world.name == "MD" && self.oracle.oracleBehavior is MDOracleBehaviorHasMark mdBehav)
		{
			if (mdBehav.holdingObject != null)
			{
				self.hands[0].pos = mdBehav.holdingObject.firstChunk.pos;
				self.hands[0].vel *= 0f;
			}
			if (mdBehav.moveToAndPickUpItem != null)
			{
				self.hands[0].vel += Custom.DirVec(self.hands[0].pos, mdBehav.moveToAndPickUpItem.firstChunk.pos) * 2f;
			}
		}
	}

	private void MoonConversation_AddEvents(On.SLOracleBehaviorHasMark.MoonConversation.orig_AddEvents orig, SLOracleBehaviorHasMark.MoonConversation self)
	{
		if (self.myBehavior is MDOracleBehaviorHasMark mdBehav && mdBehav.holdingObject is PebblesPearl pearl && pearl.oracle.ID == MoreSlugcatsEnums.OracleID.DM)
		{
			self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Oh, it is not warm anymore but these are from my notes before I lost conciousness."), 10));
			self.events.Add(new Conversation.TextEvent(self, 10, self.Translate($"{(mdBehav.State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "I'd read these, but " : "")}I don't think it'd be any use to you."), 10));

			mdBehav.readMiscMoonPearl = true;
			return;
		}

		orig(self);

		if (self.id == Conversation.ID.MoonRecieveSwarmer)
		{
			if (self.myBehavior is MDOracleBehaviorHasMark behav)
			{
				if (self.State.neuronsLeft - 1 > 2 && behav.respondToNeuronFromNoSpeakMode)
				{
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("You... Strange thing. Now this?"), 10));
					self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("I will accept your gift..."), 10));
				}
				switch (self.State.neuronsLeft - 1)
				{
					case -1:
					case 0:
						break;
					case 1:
						self.events.Add(new Conversation.TextEvent(self, 40, "...", 10));
						self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("You!"), 10));
						self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("...you...killed..."), 10));
						self.events.Add(new Conversation.TextEvent(self, 0, "...", 10));
						self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("...me"), 10));
						self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("... after... save"), 10));
						self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("... why?"), 30));
						break;
					case 2:
						self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("...thank you... better..."), 10));
						self.events.Add(new Conversation.TextEvent(self, 20, self.Translate("still, very... bad."), 10));
						break;
					case 3:
						self.events.Add(new Conversation.TextEvent(self, 20, self.Translate("Thank you... That is a little better. Thank you, creature."), 10));
						if (!behav.respondToNeuronFromNoSpeakMode)
						{
							self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("Maybe this is asking too much... But, would you bring me another one?"), 0));
							self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("I know it's a futile effort given my... imminent collapse, but can I ask... for this brief peace?"), 0));
						}
						break;
					default:
						if (behav.respondToNeuronFromNoSpeakMode)
						{
							self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("Thank you. I do wonder what you want."), 10));
							self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("You saved me, ate me, and now you attempt to make up for it."), 10));
							self.events.Add(new Conversation.TextEvent(self, 0, self.Translate("What is your true goal?"), 30));
						}
						else
						{
							if (self.State.neuronGiveConversationCounter == 0)
							{
								if (self.State.neuronsLeft < 8)
								{
									self.LoadEventsFromFile(45);
								}
								else
								{
									self.LoadEventsFromFile(19);
								}
							}
							else if (self.State.neuronGiveConversationCounter == 1)
							{
								self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("You get these at Five Pebbles'?<LINE>Thank you so much. I'm sure he won't mind."), 10));
								self.events.Add(new Conversation.TextEvent(self, 10, "...", 0));
								self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Or actually I'm sure he would, but he has so many of these~<LINE>it doesn't do him any difference.<LINE>For me though, it does! Thank you, little creature!"), 0));
							}
							else if (self.State.neuronGiveConversationCounter == 2)
							{
								self.events.Add(new Conversation.TextEvent(self, 10, "I appreciate the gesture, little messenger, but I don't believe it'll last.<LINE>The integrity of my superstructure is not sound.", 10));
							}
							else
							{
								switch (UnityEngine.Random.Range(0, 5))
								{
									case 0:
										self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("Thank you, again. I feel wonderful even knowing I will have to endure more."), 10));
										break;
									case 1:
										self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("Thank you so very much!"), 10));
										break;
									case 2:
										self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("It is strange... I'm remembering myself, but also... him."), 10));
										break;
									case 3:
										self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("Yet again you show admirable chivalry despite the unlikely chance that your act will last...<LINE>But thank you... sincerely... again."), 40));
										break;
									default:
										self.events.Add(new Conversation.TextEvent(self, 30, self.Translate("Thank you... Sincerely."), 10));
										break;
								}
							}
							self.State.neuronGiveConversationCounter++;
						}
						break;
				}
				behav.respondToNeuronFromNoSpeakMode = false;
				return;
			}
		}
	}

	private void Oracle_Collide(On.Oracle.orig_Collide orig, Oracle self, PhysicalObject otherObject, int myChunk, int otherChunk)
	{
		if (self.Consious && otherObject is Player && self.oracleBehavior is MDOracleBehaviorHasMark oracleBehav)
		{
			bool flag = true;
			if (oracleBehav.State.SpeakingTerms)
			{
				for (int i = (otherObject as Player).grasps.Length - 1; i >= 0; i--)
				{
					if ((otherObject as Player).grasps[i] != null && oracleBehav.currentConversation == null && oracleBehav.WillingToInspectItem((otherObject as Player).grasps[i].grabbed))
					{
						PhysicalObject grabbed = (otherObject as Player).grasps[i].grabbed;
						bool flag2 = false;
						for (int j = 0; j < oracleBehav.pickedUpItemsThisRealization.Count; j++)
						{
							if (oracleBehav.pickedUpItemsThisRealization[j] == (otherObject as Player).grasps[i].grabbed.abstractPhysicalObject.ID)
							{
								flag2 = true;
								break;
							}
						}
						if (!flag2 && oracleBehav.moveToAndPickUpItem == (otherObject as Player).grasps[i].grabbed)
						{
							(otherObject as Player).ReleaseGrasp(i);
							grabbed.AllGraspsLetGoOfThisObject(true);
							oracleBehav.GrabObject(grabbed);
						}
						flag = false;
						break;
					}
				}
			}
			if (flag)
			{
				oracleBehav.playerAnnoyingCounter++;
			}
		}

		orig(self, otherObject, myChunk, otherChunk);
	}

	private void Oracle_GlowerEaten(On.Oracle.orig_GlowerEaten orig, Oracle self)
	{
		orig(self);

		if (self.ID == MoreSlugcatsEnums.OracleID.DM)
		{
			(self.oracleBehavior as MDOracleBehaviorHasMark).Pain();
		}
	}

	private void PanicIcon_DrawSprites(On.MoreSlugcats.OraclePanicDisplay.PanicIcon.orig_DrawSprites orig, OraclePanicDisplay.PanicIcon self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
	{
		orig(self, sLeaser, rCam, timeStacker, camPos);
		if (rCam.room.world.name == "MD")
		{
			sLeaser.sprites[2].alpha = UnityEngine.Random.Range(0f, 6f) / 4f;
		}
	}

	private void PanicIcon_InitiateSprites(On.MoreSlugcats.OraclePanicDisplay.PanicIcon.orig_InitiateSprites orig, OraclePanicDisplay.PanicIcon self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
	{
		orig(self, sLeaser, rCam);
		if (rCam.room.world.name == "MD")
		{
			Color deepRed = new(0.2f, 0f, 0f);
			sLeaser.sprites[0].color = deepRed;
			sLeaser.sprites[2].color = deepRed;
		}
	}

	private void Oracle_SetUpMarbles(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			static bool IsMD(bool isNotCL, Oracle self)
			{
				return isNotCL && self.room.world.name != "MD";
			}

			for (int i = 0; i < 4; i++)
			{
				c.GotoNext(MoveType.After, x => x.MatchLdstr("CL"),
					x => x.MatchCallOrCallvirt(out _));
				if (i == 0) continue;

				c.Emit(OpCodes.Ldarg_0);
				c.EmitDelegate(IsMD);
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void Oracle_CreateMarble(On.Oracle.orig_CreateMarble orig, Oracle self, PhysicalObject orbitObj, Vector2 ps, int circle, float dist, int color)
	{
		if (self.room.world.name == "MD")
		{
			ps = new(UnityEngine.Random.Range(205f, 760f), UnityEngine.Random.Range(75f, 610f));
		}

		orig(self, orbitObj, ps, circle, dist, color);
	}

	private void PebblesPearl_Update(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt<DataPearl>(nameof(DataPearl.Update)));

			c.Emit(OpCodes.Ldarg_0);
			static void MDZeroG(PebblesPearl self)
			{
				if (self.room != null && self.room.world.name == "MD" && self.room.world.rainCycle.brokenAntiGrav is AntiGravity.BrokenAntiGravity zeroG)
				{
					if (zeroG.on && zeroG.progress < 1f)
					{
						self.firstChunk.vel.y += UnityEngine.Random.Range(0.02f, 0.15f);
					}
				} 
			}
			c.EmitDelegate(MDZeroG);

			static bool IsMD(PebblesPearl self)
			{
				return self.room != null && self.room.world.name == "MD";
			}
			c.Emit(OpCodes.Ldarg_0);
			c.EmitDelegate(IsMD);

			ILCursor jump = c.Clone();
			jump.GotoNext(x => x.MatchRet());
			c.Emit(OpCodes.Brtrue, jump.MarkLabel());
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void OracleGraphics_InitiateSprites(On.OracleGraphics.orig_InitiateSprites orig, OracleGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
	{
		orig(self, sLeaser, rCam);

		if (self.oracle.room.game.IsStorySession && self.oracle.room.world.name == "MD")
		{
			sLeaser.sprites[self.fadeSprite].alpha = 0f;
		}
	}
	private void OracleArm_Update(On.Oracle.OracleArm.orig_Update orig, Oracle.OracleArm self)
	{
		if (self.oracle.room.game.IsStorySession && self.oracle.room.world.name == "MD")
		{
			self.joints[1].vel += Vector2.ClampMagnitude(new Vector2(670f, 400f) - self.joints[1].pos, 50f) / 50f * 5f;
			self.joints[2].vel += Vector2.ClampMagnitude(new Vector2(650f, 300f) - self.joints[1].pos, 50f) / 50f * 5f;
			self.joints[3].vel += Vector2.ClampMagnitude(new Vector2(650f, 300f) - self.joints[1].pos, 50f) / 50f * 5f;

			float updateSpeed = (self.oracle.Consious ? 0.7f : 0.6f) + Mathf.Lerp(0.22f, 0f, (Custom.Dist(self.oracle.bodyChunks[1].pos, self.oracle.oracleBehavior.OracleGetToPos) * 0.5f) / 100f);
			self.oracle.bodyChunks[1].vel *= updateSpeed;
			self.oracle.bodyChunks[0].vel *= updateSpeed;

			float gravity = Mathf.Lerp(0f, -self.oracle.room.gravity * 0.2f, Custom.Dist(self.oracle.bodyChunks[1].pos, self.oracle.oracleBehavior.OracleGetToPos) / 100f)
				+ Mathf.Lerp(0.02f, -0.005f, self.oracle.room.gravity);

			if (self.oracle.room.world.rainCycle.brokenAntiGrav is AntiGravity.BrokenAntiGravity zeroG && zeroG.on && zeroG.progress < 1f)
			{
				gravity = 0.2f * zeroG.progress;
			}

			self.oracle.bodyChunks[1].vel.y += gravity;
			self.oracle.bodyChunks[0].vel.y += (self.oracle.room.gravity + 0.2f) * 0.02f;
			self.oracle.bodyChunks[0].vel.x += gravity * 0.1f;
			if (Custom.Dist(self.oracle.bodyChunks[1].pos, self.oracle.oracleBehavior.OracleGetToPos) > (self.oracle.room.gravity == 0f ? 50f : 10f))
			{
				self.oracle.bodyChunks[1].vel += Vector2.ClampMagnitude(self.oracle.oracleBehavior.OracleGetToPos - (self.oracle.oracleBehavior.GetToDir * self.oracle.bodyChunkConnections[0].distance) - self.oracle.bodyChunks[0].pos, 100f) / 100f;
			}

			for (int i = 0; i < self.joints.Length; i++)
			{
				self.joints[i].Update();
			}
			return;
		}
		orig(self);
	}

	private Vector2 OracleArm_BaseDir(On.Oracle.OracleArm.orig_BaseDir orig, Oracle.OracleArm self, float timeStacker)
	{
		if (self.oracle.room.game.IsStorySession && self.oracle.room.world.name == "MD")
		{
			return new(0f, -1f);
		}
		return orig(self, timeStacker);
	}

	private Vector2 OracleArm_OnFramePos(On.Oracle.OracleArm.orig_OnFramePos orig, Oracle.OracleArm self, float timeStacker)
	{
		if (self.oracle.room.game.IsStorySession && self.oracle.room.world.name == "MD")
		{
			return new(700f, 651f);
		}
		return orig(self, timeStacker);
	}

	private void Oracle_ctor1(On.Oracle.orig_ctor orig, Oracle self, AbstractPhysicalObject abstractPhysicalObject, Room room)
	{
		orig(self, abstractPhysicalObject, room);

		if (room.world.name == "MD")
		{
			if (room.game.session is StoryGameSession && ((room.game.session as StoryGameSession).saveState.deathPersistentSaveData.theMark || (ModManager.MSC && room.game.StoryCharacter == MoreSlugcatsEnums.SlugcatStatsName.Saint)))
			{
				self.oracleBehavior = new MDOracleBehaviorHasMark(self);
			}
			else
			{
				self.oracleBehavior = new MDOracleBehaviorNoMark(self);
			}

			self.marbles = [];
			self.SetUpMarbles();
			self.arm = new Oracle.OracleArm(self)
			{
				isActive = false
			};

			self.MoonLight?.HardSetAlpha(0f);
			self.SetUpSwarmers();
		}
	}

	private void OracleGraphics_DrawSprites1(On.OracleGraphics.orig_DrawSprites orig, OracleGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
	{
		orig(self, sLeaser, rCam, timeStacker, camPos);

		if (self.oracle.room != null && self.oracle.room.world.name == "MD")
		{
			sLeaser.sprites[self.MoonSigilSprite].x = sLeaser.sprites[self.MoonThirdEyeSprite].x;
			sLeaser.sprites[self.MoonSigilSprite].y = sLeaser.sprites[self.MoonThirdEyeSprite].y + 10f;
			sLeaser.sprites[self.MoonSigilSprite].alpha = !self.oracle.Consious ? 0f : Mathf.Sin((self.oracle.room.gravity != 0f ? 4.5f : UnityEngine.Random.Range(1.8f, 2.3f))* timeStacker);
		}
	}

	private void OracleGraphics_DrawSprites(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			static bool IsNotMDPleaseStopCrashingImBeggingToGod(bool isPastMoon, OracleGraphics self)
			{
				return isPastMoon && self.oracle.room.world.name != "MD";
			}

			for (int i = 0; i < 4; i++)
			{
				if (c.TryGotoNext(MoveType.After, x => x.MatchCallOrCallvirt(typeof(OracleGraphics).GetProperty(nameof(OracleGraphics.IsPastMoon)).GetGetMethod())))
				{
					if (i != 2)
					{
						c.Emit(OpCodes.Ldarg_0);
						c.EmitDelegate(IsNotMDPleaseStopCrashingImBeggingToGod);
					}
				}
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);
		}
	}

	private void Oracle_ctor(ILContext il)
	{
		try
		{
			ILCursor c = new(il);

			c.GotoNext(x => x.MatchLdarg(0),
				x => x.MatchLdarg(0),
				x => x.MatchCallOrCallvirt(out _),
				x => x.MatchLdlen(),
				x => x.MatchConvI4());

			c.MoveAfterLabels();
			c.Emit(OpCodes.Ldarg_0);
			static void MDBodyChunks(Oracle self)
			{
				if (self.room.world.name == "MD")
				{
					for (int l = 0; l < self.bodyChunks.Length;  l++)
						self.bodyChunks[l] = new BodyChunk(self, l, new(575f + 5f * (float)l, 160f - 5f * (float)l), 6f, 0.5f);
				}
			}
			c.EmitDelegate(MDBodyChunks);

			c.GotoNext(x => x.MatchLdsfld<MoreSlugcatsEnums.OracleID>(nameof(MoreSlugcatsEnums.OracleID.DM)),
				x => x.MatchCallOrCallvirt(out _),
				x => x.MatchBrfalse(out _),
				x => x.MatchLdarg(0),
				x => x.MatchLdarg(0),
				x => x.MatchNewobj<SSOracleBehavior>());

			c.GotoNext(x => x.MatchBrfalse(out _));

			c.Emit(OpCodes.Ldarg_2);
			static bool IsNotMD(bool isDM, Room self)
			{
				return isDM && self.world.name != "MD";
			}
			c.EmitDelegate(IsNotMD);
		}
		catch (Exception ex)
		{
			Logger.LogError(ex);
		}
	}

	private void AddDMILStuff(ILContext il)
	{
		try
		{
			ILCursor c = new(il);
			static bool isDMorMDRoom(bool isDM, Oracle oracle)
			{
				return isDM || oracle.room.abstractRoom.name == "MD_MOON";
			}
			while (c.TryGotoNext(MoveType.After, x => x.MatchLdstr("DM_AI"), x => x.MatchCallOrCallvirt(out _ )))
			{
				c.Emit(OpCodes.Ldarg_0);
				c.EmitDelegate(isDMorMDRoom);
			}

			c = new(il);
			static bool isDMorMDWorld(bool isDM, Oracle oracle)
			{
				return isDM || oracle.room.world.name == "MD";
			}
			while (c.TryGotoNext(MoveType.After, x => x.MatchLdstr("DM"), x => x.MatchCallOrCallvirt(out _)))
			{
				c.Emit(OpCodes.Ldarg_0);
				c.EmitDelegate(isDMorMDWorld);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError(ex);
		}
	}

	private void Room_ReadyForAI(On.Room.orig_ReadyForAI orig, Room self)
	{
		orig(self);

		if (self.game != null && self.game.IsStorySession && self.abstractRoom.name == "MD_MOON")
		{
			self.oracleWantToSpawn = MoreSlugcatsEnums.OracleID.DM;
			Oracle oracle = new(new AbstractPhysicalObject(self.world, AbstractPhysicalObject.AbstractObjectType.Oracle, null, new WorldCoordinate(self.abstractRoom.index, 15, 15, -1), self.game.GetNewID()), self);
			self.AddObject(oracle);

			self.waitToEnterAfterFullyLoaded = Math.Max(self.waitToEnterAfterFullyLoaded, 80);
		}
	}

	private void Inspector_InitiateGraphicsModule(On.MoreSlugcats.Inspector.orig_InitiateGraphicsModule orig, MoreSlugcats.Inspector self)
	{
		if (self.ownerIterator == -1 && self.room.game.IsStorySession && self.room.world.region != null && self.room.world.region.name == "MD")
		{
			self.ownerIterator = 1;
		}

		orig(self);
	}

	private void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
	{
		orig(self);

		Color NSHColor = Color.Lerp(new Color(1f, 1f, 1f), PlayerGraphics.SlugcatColor(self.CharacterForColor), 0.5f);
		if (self.lightSource == null && !self.player.glowing && self.player.objectInStomach != null && self.player.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.NSHSwarmer)
		{
			self.lightSource = new LightSource(self.player.mainBodyChunk.pos, false, NSHColor, self.player)
			{
				requireUpKeep = true,
				setRad = 100f,
				setAlpha = 1f
			};
			self.player.room.AddObject(self.lightSource);
		}
		else if (!self.player.glowing && self.lightSource != null && self.player.objectInStomach == null)
		{
			self.lightSource.Destroy();
			self.lightSource = null;
		}
	}

	private void NSHSwarmer_ctor(On.NSHSwarmer.orig_ctor orig, NSHSwarmer self, AbstractPhysicalObject abstractPhysicalObject)
	{
		orig(self, abstractPhysicalObject);
		NSHCwt.NSHcwt.GetOrCreateValue(self);
	}

	private void NSHSwarmer_Update(On.NSHSwarmer.orig_Update orig, NSHSwarmer self, bool eu)
	{
		orig(self, eu);
		if (NSHCwt.NSHcwt.TryGetValue(self, out NSHCwt nsh))
		{
			if (nsh.lightSource == null)
			{
				nsh.lightSource = new(self.firstChunk.pos, false, self.myColor, self)
				{
					affectedByPaletteDarkness = 1f
				};
				self.room.AddObject(nsh.lightSource);
			}
			else
			{
				nsh.lightSource.setPos = new Vector2?(self.firstChunk.pos);
				nsh.lightSource.setRad = 250f;
				nsh.lightSource.setAlpha = 1f;
				if (nsh.lightSource.slatedForDeletetion || nsh.lightSource.room != self.room)
				{
					nsh.lightSource.Destroy();
					nsh.lightSource = null;
				}
			}
		}
	}
}

public class NSHCwt
{
	public static ConditionalWeakTable<NSHSwarmer, NSHCwt> NSHcwt = new();
	public LightSource lightSource;
}
