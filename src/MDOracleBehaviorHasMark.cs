using HUD;
using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace OlderHunter;

internal class MDOracleBehaviorNoMark : SLOracleBehaviorNoMark
{
	private MDOraclePanicDisplay panicDisplay;
	private bool addedPanic;

	public override Vector2 OracleGetToPos => BaseGetToPos;

	public override Vector2 BaseGetToPos => new(580f, 159f);

	public override Vector2 GetToDir => new(-0.3f, 1f);

	public MDOracleBehaviorNoMark(Oracle oracle) : base(oracle) { }

	public override void Update(bool eu)
	{
		base.Update(eu);
	}

	public override void UnconciousUpdate()
	{
		base.UnconciousUpdate();
		RandomPowerDown();
	}

	private void RandomPowerDown()
	{
		if (oracle.room.world.rainCycle.brokenAntiGrav is AntiGravity.BrokenAntiGravity grav)
		{
			if (panicDisplay != null && !panicDisplay.slatedForDeletetion && oracle.mySwarmers.Count > 0 && UnityEngine.Random.value < 0.003f)
			{
				int swrmrIndex = UnityEngine.Random.Range(0, oracle.mySwarmers.Count);
				if (swrmrIndex < 0 || swrmrIndex >= oracle.mySwarmers.Count)
				{
					return;
				}
				for (int i = 0; i < 20; i++)
				{
					oracle.room.AddObject(new Spark(oracle.mySwarmers[swrmrIndex].firstChunk.pos, Custom.RNV() * UnityEngine.Random.value * 40f, new Color(1f, 1f, 1f), null, 30, 120));
				}
				BodyChunk firstChunk = oracle.mySwarmers[swrmrIndex].firstChunk;
				firstChunk.vel.y = firstChunk.vel.y - 4f;
				oracle.room.PlaySound(SoundID.Moon_Wake_Up_Swarmer_Ping, 0f, 0.7f, 1f);
			}

			if (panicDisplay != null && panicDisplay.slatedForDeletetion)
				panicDisplay = null;

			if (panicDisplay == null && !addedPanic && grav.on && grav.counter <= 5 && UnityEngine.Random.value < 0.06f)
			{
				addedPanic = true;
				panicDisplay = new(oracle);
				oracle.room.AddObject(panicDisplay);
			}
			if (addedPanic && !grav.on)
				addedPanic = false;
		}
	}
}

internal class MDOracleBehaviorHasMark : SLOracleBehaviorHasMark
{
	private bool reactedToDeathScreen;
	private MDOraclePanicDisplay panicDisplay;
	private bool addedPanic;
	private int itemInspectAnnoyance;
	private bool waitingToGrab;
	private int tryMoveTimer;
	private MDOracleWakeUpProcedure wakeUpProcedure;
	internal bool readMiscMoonPearl;
	private int attemptsToPickUp;
	private bool everToldHowToThrow;
	private int toldDirections;
	private bool waitingForNextInput;
	private bool toldDirLine;
	private bool readyToGrabFromThrow;
	private Creature lastThrownBy;

	public override Vector2 OracleGetToPos => BaseGetToPos;

	public override Vector2 BaseGetToPos => new(580f, 159f);

	public override Vector2 GetToDir => new(-0.3f, 1f);

	public MDOracleBehaviorHasMark(Oracle oracle) : base(oracle)
	{
		oracle.health = Mathf.InverseLerp(0f, 8f, (float)State.neuronsLeft);
	}

	public override void Update(bool eu)
	{
		base.Update(eu);
		if (oracle.Consious && !stillWakingUp)
		{
			for (int j = 0; j < oracle.room.abstractRoom.entities.Count; j++)
			{
				if (oracle.room.abstractRoom.entities[j] is AbstractPhysicalObject && (oracle.room.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject != null && Custom.DistLess((oracle.room.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject.firstChunk.pos, oracle.firstChunk.pos, 500f) && (oracle.room.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject.grabbedBy.Count == 0 && (oracle.room.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject is OracleSwarmer)
				{
					OracleSwarmer oracleSwarmer = (oracle.room.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject as OracleSwarmer;
					oracleSwarmer.affectedByGravity = Mathf.InverseLerp(300f, 500f, Vector2.Distance(oracleSwarmer.firstChunk.pos, oracle.firstChunk.pos));
					if (reelInSwarmer == null && oracleSwarmer is SSOracleSwarmer && holdingObject == null)
					{
						reelInSwarmer = oracleSwarmer as SSOracleSwarmer;
					}
				}
			}
			if (reelInSwarmer != null && holdingObject == null)
			{
				swarmerReelIn = Mathf.Min(1f, swarmerReelIn + 0.016666668f);
				reelInSwarmer.firstChunk.vel *= Custom.LerpMap(swarmerReelIn, 0.4f, 1f, 1f, 0.3f, 6f);
				reelInSwarmer.firstChunk.vel += Custom.DirVec(reelInSwarmer.firstChunk.pos, oracle.firstChunk.pos) * 3.2f * swarmerReelIn;
				if (Custom.DistLess(reelInSwarmer.firstChunk.pos, oracle.firstChunk.pos, 30f))
				{
					GrabObject(reelInSwarmer);
					reelInSwarmer = null;
				}
			}
			else
			{
				swarmerReelIn = 0f;
			}
			if (!hasNoticedPlayer)
			{
				RandomPowerDown();
				if (safariCreature != null)
				{
					lookPoint = safariCreature.mainBodyChunk.pos;
				}
				else
				{
					lookPoint = OracleGetToPos;
				}
				if (ModManager.CoopAvailable)
				{
					if (PlayersInRoom.Count > 0)
					{
						player = (from x in PlayersInRoom
								  orderby Custom.Dist(x.mainBodyChunk.pos, oracle.firstChunk.pos)
								  select x).FirstOrDefault();
					}
				}
				if (player != null && player.room == oracle.room && !player.inShortcut)
				{
					hasNoticedPlayer = true;
					oracle.firstChunk.vel += Custom.DegToVec(45f) * 3f;
					oracle.bodyChunks[1].vel += Custom.DegToVec(-90f) * 2f;
				}
			}
			if (holdingObject != null)
			{
				if (!oracle.Consious || holdingObject.grabbedBy.Count > 0)
				{
					if (holdingObject.grabbedBy.Count > 0)
					{
						PlayerInterruptByTakingItem();
					}
					holdingObject = null;
				}
				else
				{
					holdingObject.firstChunk.MoveFromOutsideMyUpdate(eu, oracle.firstChunk.pos + new Vector2(-18f, -7f));
					holdingObject.firstChunk.vel *= 0f;
					if (holdingObject is SSOracleSwarmer && (oracle.room.game.cameras[0].hud.dialogBox == null || oracle.room.game.cameras[0].hud.dialogBox.messages.Count < 1))
					{
						convertSwarmerCounter++;
						if (convertSwarmerCounter > 40)
						{
							Vector2 pos = holdingObject.firstChunk.pos;
							holdingObject.Destroy();
							holdingObject = null;
							SLOracleSwarmer sloracleSwarmer = new(new AbstractPhysicalObject(oracle.room.world, AbstractPhysicalObject.AbstractObjectType.SLOracleSwarmer, null, oracle.room.GetWorldCoordinate(pos), oracle.room.game.GetNewID()), oracle.room.world);
							oracle.room.abstractRoom.entities.Add(sloracleSwarmer.abstractPhysicalObject);
							sloracleSwarmer.firstChunk.HardSetPosition(pos);
							oracle.room.AddObject(sloracleSwarmer);
							ConvertingSSSwarmer();
						}
					}
				}
			}
			oracle.WeightedPush(0, 1, GetToDir, 1.5f * Mathf.InverseLerp(60f, 20f, Mathf.Abs(OracleGetToPos.x - oracle.firstChunk.pos.x)));
		}
		else
		{
			oracle.room.socialEventRecognizer.ownedItemsOnGround.Clear();
			holdingObject = null;
			moveToAndPickUpItem = null;
			return;
		}

		if (player != null && hasNoticedPlayer)
		{
			if (currentConversation != null && !reactedToDeathScreen && currentConversation.id == Conversation.ID.Moon_Red_First_Conversation && currentConversation.events.Count >= 3 && currentConversation.events[1] is Conversation.TextEvent text && text.text == Translate("..."))
			{
				text.initialWait = 20;
				text.textLinger = 120;
				currentConversation.events[2].initialWait = 320;
				reactedToDeathScreen = true;
				panicDisplay = new MDOraclePanicDisplay(oracle);
				oracle.room.AddObject(panicDisplay);
			}
			else if (panicDisplay != null && !panicDisplay.slatedForDeletetion && panicDisplay.timer >= 40)
			{
				lookPoint = Vector2.Lerp(lookPoint, new(0f, 500f), 0.2f);
			}
			else if (ModManager.CoopAvailable)
			{
				IEnumerable<Player> source = from p in base.PlayersInRoom
											 where p.mainBodyChunk.pos.x > 1160f
											 select p;
				if (base.PlayersInRoom.Count > 0 && source.Count<Player>() > 0)
				{
					this.player = (from x in source
								   orderby x.mainBodyChunk.pos.x
								   select x).ToList<Player>()[0];
				}
			}
			else
			{
				lookPoint = player.DangerPos;
			}
			if (ModManager.MMF && player.dead)
			{
				TalkToDeadPlayer();
			}
			if (!stillWakingUp && !conversationAdded && oracle.room.game.session is StoryGameSession)
			{
				InitateConversation();
				State.playerEncounters++;
				State.playerEncountersWithMark++;
				conversationAdded = true;
			}
			if (player.room != oracle.room || player.inShortcut)
			{
				playerLeavingCounter++;
			}
			else
			{
				playerLeavingCounter = 0;
			}
			if (player.room == oracle.room && Custom.DistLess(player.mainBodyChunk.pos, oracle.firstChunk.pos, 100f) && !Custom.DistLess(player.mainBodyChunk.lastPos, player.mainBodyChunk.pos, 1.4f) && !waitingToGrab)
			{
				playerAnnoyingCounter++;
			}
			else
			{
				playerAnnoyingCounter--;
			}
			playerAnnoyingCounter = Custom.IntClamp(playerAnnoyingCounter, 0, 251);
			bool holdingSLNeuron = player.grasps.Any(x => x != null && x.grabbed is SLOracleSwarmer);
			if (!State.SpeakingTerms && currentConversation != null)
			{
				currentConversation.Destroy();
			}
			if (!rainInterrupt && player.room == oracle.room && oracle.room.world.rainCycle.TimeUntilRain < 1600 && oracle.room.world.rainCycle.pause < 1)
			{
				InterruptRain();
				rainInterrupt = true;
				currentConversation?.Destroy();
			}
			if (holdingSLNeuron)
			{
				if (currentConversation != null)
				{
					if (!currentConversation.paused || pauseReason != PauseReason.GrabNeuron)
					{
						currentConversation.paused = true;
						pauseReason = PauseReason.GrabNeuron;
						InterruptPlayerHoldNeuron();
					}
				}
				else if (!playerHoldingNeuronNoConvo)
				{
					playerHoldingNeuronNoConvo = true;
					InterruptPlayerHoldNeuron();
				}
			}
			if (currentConversation != null)
			{
				playerHoldingNeuronNoConvo = false;
				playerIsAnnoyingWhenNoConversation = false;
				if (currentConversation.slatedForDeletion)
				{
					currentConversation = null;
				}
				else
				{
					if (playerLeavingCounter > 10)
					{
						if (!currentConversation.paused)
						{
							currentConversation.paused = true;
							pauseReason = PauseReason.Leave;
							InterruptPlayerLeavingMessage();
						}
					}
					else if (playerAnnoyingCounter > 250 && !oracle.room.game.IsMoonActive())
					{
						if (!currentConversation.paused)
						{
							currentConversation.paused = true;
							pauseReason = PauseReason.Annoyance;
							InterruptPlayerAnnoyingMessage();
						}
					}
					else if (currentConversation.paused)
					{
						if (resumeConversationAfterCurrentDialoge)
						{
							if (dialogBox.messages.Count == 0)
							{
								currentConversation.paused = false;
								resumeConversationAfterCurrentDialoge = false;
								currentConversation.RestartCurrent();
							}
						}
						else if ((pauseReason == PauseReason.Leave && player.room == oracle.room) || (pauseReason == PauseReason.Annoyance && playerAnnoyingCounter == 0) || (pauseReason == PauseReason.GrabNeuron && !holdingSLNeuron))
						{
							resumeConversationAfterCurrentDialoge = true;
							ResumePausedConversation();
						}
					}
					currentConversation.Update();
				}
			}
			else if (State.SpeakingTerms)
			{
				if (playerHoldingNeuronNoConvo && !holdingSLNeuron)
				{
					playerHoldingNeuronNoConvo = false;
					PlayerReleaseNeuron();
				}
				else if (playerAnnoyingCounter > 80 && !playerIsAnnoyingWhenNoConversation && !oracle.room.game.IsMoonActive())
				{
					playerIsAnnoyingWhenNoConversation = true;
					PlayerAnnoyingWhenNotTalking();
				}
				else if (playerAnnoyingCounter < 10 && playerIsAnnoyingWhenNoConversation)
				{
					playerIsAnnoyingWhenNoConversation = false;
					if (State.annoyances == 1)
					{
						if (State.neuronsLeft == 3)
						{
							dialogBox.Interrupt("...thank you.", 7);
						}
						else if (State.neuronsLeft > 3)
						{
							dialogBox.Interrupt(Translate("Thank you."), 7);
						}
					}
				}
			}
		}
		
		if (moveToAndPickUpItem != null && !moveToAndPickUpItem.slatedForDeletetion)
		{
			moveToItemDelay++;
			if (!WillingToInspectItem(moveToAndPickUpItem))
			{
				moveToAndPickUpItem = null;
				return;
			}
			else if (Custom.DistLess(moveToAndPickUpItem.firstChunk.pos, oracle.firstChunk.pos, 20f))
			{
				if (dialogBox.messages.Count > 0 && moveToItemDelay > 100)
				{
					dialogBox.Interrupt(Translate($"Thank you{(State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "!" : ".")}"), 0);
				}
				GrabObject(moveToAndPickUpItem);
				moveToAndPickUpItem = null;
				waitingToGrab = false;
				return;
			}
			else if (itemInspectAnnoyance > 560 || attemptsToPickUp > 10)
			{
				dialogBox.Interrupt(Translate("..."), 40);
				moveToAndPickUpItem = null;
				itemInspectAnnoyance = 0;
				waitingToGrab = false;
				return;
			}

			if ((attemptsToPickUp > 0 && Custom.DistLess(moveToAndPickUpItem.firstChunk.pos, oracle.firstChunk.pos, 60f)) || (attemptsToPickUp == 0 && moveToAndPickUpItem.grabbedBy.Count == 0))
				tryMoveTimer--;
			if (tryMoveTimer <= 1)
			{
				float jerk = UnityEngine.Random.Range(1.1f, 2.2f);
				tryMoveTimer = UnityEngine.Random.Range(40, 65);
				Vector2 jerkVec = -Custom.DirVec(moveToAndPickUpItem.firstChunk.pos, oracle.firstChunk.pos);
				oracle.bodyChunks[1].vel += jerkVec;
				oracle.bodyChunks[0].vel += jerkVec * 0.8f;
			}

			if (moveToAndPickUpItem is not Weapon && moveToAndPickUpItem.grabbedBy.Count == 0 && (!waitingForNextInput || readyToGrabFromThrow) && moveToAndPickUpItem.firstChunk.vel.magnitude > 0.3f && Custom.DistLess(moveToAndPickUpItem.firstChunk.pos, oracle.firstChunk.pos, 80f) && (dialogBox.messages.Count == 0 || readyToGrabFromThrow))
			{
				attemptsToPickUp++;

				switch (UnityEngine.Random.Range(0, 5))
				{
					case 0:
						dialogBox.Interrupt(Translate(State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "Almost got it! Try again, <PLAYERNAME>." : "Almost had it..."), 20);
						break;

					case 1:
						dialogBox.Interrupt(Translate("Ah... Once more?"), 20);
						break;

					case 2:
						dialogBox.Interrupt(Translate(State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "Nearly there!" : "Nearly."), 20);
						break;

					case 3:
						dialogBox.Interrupt(Translate($"So close{(State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "!" : ".")}"), 20);
						break;

					case 4:
						dialogBox.Interrupt(Translate($"...{(State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes ? "!" : "")}"), 20);
						break;
				}
				if (readyToGrabFromThrow)
				{
					readyToGrabFromThrow = false;
					dialogBox.NewMessage("You'll get it next time.", 0);
				}
			}

			if (moveToAndPickUpItem is Spear spear)
			{
				if (spear.grabbedBy.Count > 0) lastThrownBy = null;
				if (spear.thrownBy != null && lastThrownBy != spear.thrownBy && dialogBox.messages.Count == 0)
				{
					lastThrownBy = spear.thrownBy;
					dialogBox.Interrupt(Translate("Ah, please do not throw it!"), 20);
				}
				else if (spear.stuckInWall != null)
				{
					dialogBox.Interrupt(Translate("Oh..."), 20);
					moveToAndPickUpItem = null;
					return;
				}
			}

			if (moveToItemDelay == 180 && attemptsToPickUp == 0 && currentConversation == null)
			{
				if (State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes)
				{
					dialogBox.Interrupt(Translate("Excuse me..."), 20);
					switch (UnityEngine.Random.Range(0, 3))
					{
						case 0:
							dialogBox.NewMessage(Translate($"I cannot seem to reach it, <PLAYERNAME>. Could you help me out and try to {(ObjectIsTossable(moveToAndPickUpItem) ? "toss it up here" : "carefully pass it to me")}?"), 20);
							break;
						case 1:
							dialogBox.NewMessage(Translate("It's too far away, can you use the alternating gravity to give it to me?"), 20);
							break;
						case 2:
							dialogBox.NewMessage(Translate("I'm afraid I cannot move from my position to inspect your gift."), 20);
							break;
					}
				}
				else
				{
					switch (UnityEngine.Random.Range(0, 3))
					{
						case 0:
							dialogBox.NewMessage(Translate("I can't reach it, <PLAYERNAME>."), 20);
							break;
						case 1:
							dialogBox.NewMessage(Translate("It's too far away!"), 20);
							break;
						case 2:
							dialogBox.NewMessage(Translate("I cannot move, <PLAYERNAME>."), 20);
							break;
					}
				}
			}

			if (moveToItemDelay > 300 && currentConversation == null)
			{
				if ((moveToAndPickUpItem.grabbedBy.Count == 0 || !Custom.DistLess(moveToAndPickUpItem.firstChunk.pos, oracle.firstChunk.pos, 130f)) && moveToAndPickUpItem.firstChunk.vel.magnitude < 0.2f && dialogBox.messages.Count == 0)
					itemInspectAnnoyance++;

				if (moveToAndPickUpItem.grabbedBy.Count > 0 && attemptsToPickUp > 0 && State.GetOpinion == SLOrcacleState.PlayerOpinion.Likes)
				{
					Player itemHolder = (from player in PlayersInRoom from grasp in player.grasps where grasp != null && grasp.grabbed != null && grasp.grabbed == moveToAndPickUpItem select player).FirstOrDefault();
					if (itemHolder != null) {
						Vector2 playerPos = itemHolder.DangerPos;

						float rightThrowPos = 696f;

						if (dialogBox.messages.Count == 0 && !everToldHowToThrow)
						{
							everToldHowToThrow = true;
							dialogBox.NewMessage(Translate("Perhaps I can help direct you on where to throw it?"), 20);
						}

						if (itemHolder.input[0].x == 0 && !waitingForNextInput && (toldDirections > 0 || dialogBox.messages.Count == 0))
						{
							if (!toldDirLine)
							{
								toldDirLine = true;
								dialogBox.NewMessage(Translate($"The optimal throwing position is to your {(itemHolder.firstChunk.pos.x < rightThrowPos ? "right" : "left")}, <PLAYERNAME>."), 20);
							}
							else if (toldDirections == 0 && dialogBox.messages.Count == 0)
							{
								toldDirections++;
								waitingForNextInput = true;
							}
							else
							{
								toldDirections++;
								waitingForNextInput = true;
								if (!Custom.DistLess(playerPos, new Vector2(rightThrowPos, playerPos.y), 15f))
								{
									readyToGrabFromThrow = false;
									if (playerPos.x < rightThrowPos)
									{
										dialogBox.Interrupt(Translate(toldDirections > 3 ? "Right." : "A little right..."), 0);
									}
									else if (playerPos.x > rightThrowPos)
									{
										dialogBox.Interrupt(Translate(toldDirections > 3 ? "Left." : "A little left..."), 0);
									}
								}
								else
								{
									if (oracle.room.gravity < 0.7f)
									{
										dialogBox.Interrupt(Translate("Don't move."), 0);
									}
									else
									{
										if (rightThrowPos > oracle.firstChunk.pos.x && itemHolder.flipDirection > 0)
										{
											dialogBox.Interrupt(Translate("Now, turn left."), 0);
										}
										else
										{
											readyToGrabFromThrow = true;
											dialogBox.Interrupt(Translate("Now, throw it!"), 0);
										}
									}
								}
							}
						}
						else if (itemHolder.input[0].x != 0)
						{
							waitingForNextInput = false;
						}
					}
				}
				
				if (itemInspectAnnoyance == 340)
				{
					itemInspectAnnoyance++;
					switch (UnityEngine.Random.Range(0, 3))
					{
						case 0:
							dialogBox.Interrupt(Translate("Do you not care to know?"), 20);
							break;
						case 1:
							dialogBox.Interrupt(Translate("Please..."), 20);
							break;
						case 2:
							dialogBox.Interrupt(Translate("Are you no longer interested?"), 20);
							break;
					}
				}
			}
		}
		else
		{
			if (moveToAndPickUpItem != null && moveToAndPickUpItem.slatedForDeletetion)
				dialogBox.Interrupt(Translate("Oh..."), 20);
			moveToAndPickUpItem = null;
			waitingForNextInput = false;
			toldDirections = 0;
			moveToItemDelay = 0;
			attemptsToPickUp = 0;

			if ((ModManager.MSC || (!DamagedMode && State.SpeakingTerms)) && (wakeUpProcedure == null || wakeUpProcedure.slatedForDeletetion) && (currentConversation == null || currentConversation.slatedForDeletion) && holdingObject == null && reelInSwarmer == null && moveToAndPickUpItem == null)
			{
				PhysicalObject potentialInspectItem = oracle.room.socialEventRecognizer.ownedItemsOnGround.Find(item => item?.item != null && Custom.DistLess(item.item.firstChunk.pos, oracle.firstChunk.pos, 180f) && WillingToInspectItem(item.item))?.item;
				if (potentialInspectItem != null && !pickedUpItemsThisRealization.Any(x => x == potentialInspectItem.abstractPhysicalObject.ID) && potentialInspectItem.grabbedBy.Count == 0)
				{
					moveToAndPickUpItem = potentialInspectItem;
					currentConversation?.Destroy();
					currentConversation = null;
					PlayerPutItemOnGround();
					waitingToGrab = true;
				}
			}
		}
		if (player != null)
		{
			int l = 0;
			while (l < player.grasps.Length)
			{
				if (player.grasps[l] != null && player.grasps[l].grabbed is SLOracleSwarmer)
				{
					protest = true;
					oracle.bodyChunks[0].vel += Custom.RNV() * oracle.health * UnityEngine.Random.value;
					oracle.bodyChunks[1].vel += Custom.RNV() * oracle.health * UnityEngine.Random.value * 2f;
					protestCounter += 0.045454547f;
					lookPoint = oracle.bodyChunks[0].pos + Custom.PerpendicularVector(oracle.bodyChunks[1].pos, oracle.bodyChunks[0].pos) * Mathf.Sin(protestCounter * 3.1415927f * 2f) * 145f;
					if (UnityEngine.Random.value < 0.033333335f)
					{
						armsProtest = !armsProtest;
						break;
					}
					break;
				}
				else
				{
					l++;
				}
			}
		}
		if (!protest)
		{
			armsProtest = false;
		}
		if (holdingObject != null)
		{
			describeItemCounter++;
			if (!protest && (currentConversation == null || !currentConversation.paused))
			{
				lookPoint = holdingObject.firstChunk.pos + Custom.DirVec(oracle.firstChunk.pos, holdingObject.firstChunk.pos) * 100f;
			}
			if (holdingObject is not SSOracleSwarmer && describeItemCounter > 40 && currentConversation == null)
			{
				if (ModManager.MMF && throwAwayObjects)
				{
					holdingObject.firstChunk.vel = new Vector2(-5f + (float)UnityEngine.Random.Range(-8, -11), 8f + (float)UnityEngine.Random.Range(1, 3));
					oracle.room.PlaySound(SoundID.Slugcat_Throw_Rock, oracle.firstChunk);
				}
				holdingObject = null;
				return;
			}
		}
		else
		{
			describeItemCounter = 0;
		}
	}

	private bool ObjectIsTossable(PhysicalObject item)
	{
		if (item is JellyFish) return false;
		if (item is Hazer hazer && !hazer.dead) return false;
		if (item is FireEgg) return false;
		if (item is PuffBall) return false;
		if (item is Spear spear && (spear.abstractSpear.explosive || spear.abstractSpear.electricCharge > 0 || spear.abstractSpear.poison > 0f)) return false;
		if (item is Rock) return false;
		if (item is FlareBomb) return false;
		if (item is FirecrackerPlant) return false;

		return true;
	}

	private new bool WillingToInspectItem(PhysicalObject item)
	{
		var result = base.WillingToInspectItem(item);

		if (result && item is PebblesPearl pearl && pearl.oracle.ID == MoreSlugcatsEnums.OracleID.DM && readMiscMoonPearl)
			return false;
		return result;
	}

	private new void InitateConversation()
	{
		if (!State.SpeakingTerms)
		{
			dialogBox.NewMessage("...", 10);
			return;
		}
		if (oracle.room.game.StoryCharacter == SlugcatStats.Name.Red)
		{
			if (State.playerEncountersWithMark <= 0)
			{
				if (State.playerEncounters < 0)
				{
					State.playerEncounters = 0;
				}
				currentConversation = new MoonConversation(Conversation.ID.Moon_Red_First_Conversation, this, MiscItemType.NA);
				return;
			}
			else
			{
				if (player.grasps.Any(x => x != null && x.grabbed is SSOracleSwarmer))
				{
					PlayerHoldingSSNeuronsGreeting();
					return;
				}
				if (State.playerEncountersWithMark != 1)
				{
					ThirdAndUpGreeting();
					return;
				}
				currentConversation = new MoonConversation(Conversation.ID.Moon_Red_Second_Conversation, this, MiscItemType.NA);
			}
				return;
		}
		base.InitateConversation();
	}

	private new void InterruptPlayerHoldNeuron()
	{
		if (oracle.room.game.StoryCharacter == SlugcatStats.Name.Red)
		{
			float value = UnityEngine.Random.value;
			if (value <= 0.25f)
			{
				dialogBox.Interrupt((!DamagedMode) ? Translate("No, please, release it!") : Translate("NO! ... no. Let it go, please."), 10);
			}
			else if (value <= 0.5f)
			{
				dialogBox.Interrupt((!DamagedMode) ? Translate("Wait, that's not food!") : Translate("not... edible, please."), 10);
			}
			else if (value <= 0.75f)
			{
				dialogBox.Interrupt((!DamagedMode) ? Translate("What are you doing? Stop!") : Translate("stop, don... don't!"), 10);
			}
			else
			{
				dialogBox.Interrupt((!DamagedMode) ? Translate("Please, don't touch those! I don't have many left.") : Translate("LET GO! p please"), 10);
			}
			if (!DamagedMode)
			{
				if (!State.hasToldPlayerNotToEatNeurons)
				{
					value = UnityEngine.Random.value;
					if (value <= 0.33f)
					{
						dialogBox.NewMessage(Translate("Despite some power to my facility being restored, those are still crucial to my survival!"), 10);
					}
					else if (value <= 0.67f)
					{
						dialogBox.NewMessage(Translate("Those are the only memories I have left. I will cease functioning without them."), 10);
					}
					else
					{
						dialogBox.NewMessage(Translate("Your intention was to help me, was it not? Then please don't play with those!"), 10);
					}
				}
				else
				{
					dialogBox.NewMessage(Translate("Why would you take one of these after helping me? I do not understand your logic,<LINE><PLAYERNAME>, put it back."), 10);
				}
			}
			State.InfluenceLike(-0.1f);
			return;
		}
		base.InterruptPlayerHoldNeuron();
	}

	public override void UnconciousUpdate()
	{
		InitCutsceneObjects();
		RandomPowerDown();
		FindPlayer();
	}

	private void RandomPowerDown()
	{
		if (oracle.room.world.rainCycle.brokenAntiGrav is AntiGravity.BrokenAntiGravity grav)
		{
			if (panicDisplay != null && !panicDisplay.slatedForDeletetion && oracle.mySwarmers.Count > 0 && UnityEngine.Random.value < 0.003f)
			{
				int swrmrIndex = UnityEngine.Random.Range(0, oracle.mySwarmers.Count);
				if (swrmrIndex < 0 || swrmrIndex >= oracle.mySwarmers.Count)
				{
					return;
				}
				for (int i = 0; i < 20; i++)
				{
					oracle.room.AddObject(new Spark(oracle.mySwarmers[swrmrIndex].firstChunk.pos, Custom.RNV() * UnityEngine.Random.value * 40f, new Color(1f, 1f, 1f), null, 30, 120));
				}
				BodyChunk firstChunk = oracle.mySwarmers[swrmrIndex].firstChunk;
				firstChunk.vel.y = firstChunk.vel.y - 4f;
				oracle.room.PlaySound(SoundID.Moon_Wake_Up_Swarmer_Ping, 0f, 0.7f, 1f);
			}

			if (panicDisplay != null && panicDisplay.slatedForDeletetion)
				panicDisplay = null;

			if (panicDisplay == null && !addedPanic && grav.on && grav.counter <= 5 && UnityEngine.Random.value < 0.06f)
			{
				addedPanic = true;
				panicDisplay = new(oracle);
				oracle.room.AddObject(panicDisplay);
			}
			if (addedPanic && !grav.on)
				addedPanic = false;
		}
	}

	internal new void InitCutsceneObjects()
	{
		if (!initWakeUpProcedure && player != null && oracle.room.game.IsStorySession && oracle.room.game.StoryCharacter == SlugcatStats.Name.Red && State.neuronsLeft < 1)
		{
			wakeUpProcedure = new MDOracleWakeUpProcedure(oracle);
			oracle.room.AddObject(wakeUpProcedure);
			initWakeUpProcedure = true;
			return;
		}
		base.InitCutsceneObjects();
	}

	internal void HitByWeapon(Weapon weapon)
	{
		if (moveToAndPickUpItem != null)
		{
			if (moveToAndPickUpItem == weapon)
			{
				dialogBox.Interrupt(Translate("Please, don't throw it at me! I will not tolerate this behavior!"), 20);
			}
			else if (readyToGrabFromThrow)
			{
				dialogBox.Interrupt(Translate("You miss me with your gift, but you can hit me with that?"), 20);
			}
			else
			{
				dialogBox.Interrupt(Translate("Why?"), 20);
			}
			moveToAndPickUpItem = null;
		}
	}
}

internal class MDOracleWakeUpProcedure : SLOracleWakeUpProcedure
{
	public MDOracleWakeUpProcedure(Oracle oracle) : base(oracle)
	{
		phase = Phase.LookingForSwarmer;
		UnityEngine.Debug.Log("Loaded MD moon reboot script!");
	}

	public override void Update(bool eu)
	{
		evenUpdate = eu;

		// Base code modified for new wake up location
		inPhaseCounter++;
		totCounter++;
		if (resqueSwarmer != null && (int)phase > 1 && (int)phase < 4 && resqueSwarmer.grabbedBy.Count > 0)
		{
			phase = Phase.WaitingForSwarmerRelease;
		}
		if (phase != Phase.LookingForSwarmer)
		{
			if (phase == Phase.WaitingForSwarmerRelease)
			{
				if (resqueSwarmer.room == room)
				{
					if (resqueSwarmer.grabbedBy.Count == 0)
					{
						NextPhase();
						return;
					}
					if (resqueSwarmer.grabbedBy.Count > 0 && UnityEngine.Random.value < 0.033333335f)
					{
						for (int i = resqueSwarmer.grabbedBy.Count - 1; i >= 0; i--)
						{
							resqueSwarmer.grabbedBy[i].Release();
						}
						resqueSwarmer.firstChunk.vel.y = 7f;
						for (int j = 0; j < 7; j++)
						{
							room.AddObject(new Spark(resqueSwarmer.firstChunk.pos, Custom.RNV() * Mathf.Lerp(4f, 16f, UnityEngine.Random.value), resqueSwarmer.myColor, null, 9, 40));
						}
						NextPhase();
						return;
					}
				}
			}
			else if (phase == Phase.GoToRoom)
			{
				resqueSwarmer.storyFly = true;
				Vector2 vector = new(280f, 550f);
				vector += Custom.DegToVec((float)totCounter * 6.2f) * 100f;
				resqueSwarmer.storyFlyTarget = vector;
				if (Custom.DistLess(resqueSwarmer.firstChunk.pos, vector, 300f) && room.ViewedByAnyCamera(resqueSwarmer.firstChunk.pos, 0f))
				{
					customCounter++;
					if (customCounter > 90)
					{
						NextPhase();
						return;
					}
				}
			}
			else if (phase == Phase.GoToAboveOracle)
			{
				resqueSwarmer.storyFly = true;
				Vector2 vector = Vector2.Lerp((SLOracle.oracleBehavior as MDOracleBehaviorHasMark).BaseGetToPos + new Vector2(0, 150f), SLOracle.firstChunk.pos, Custom.LerpMap((float)inPhaseCounter, 0f, 80f, 0f, 0.8f, 2f));
				vector += Custom.DegToVec((float)totCounter * 6.2f) * Custom.LerpMap((float)inPhaseCounter, 0f, 80f, 100f, 0f);
				resqueSwarmer.storyFlyTarget = vector;
				if (inPhaseCounter > 80)
				{
					room.game.manager.CueAchievement(RainWorld.AchievementID.HunterPayload, 5f);
					NextPhase();
					return;
				}
			}
			else if (phase == Phase.GoToOracle)
			{
				if (room.world.rainCycle.TimeUntilRain < 4800)
				{
					room.world.rainCycle.pause = 4800;
				}
				resqueSwarmer.storyFly = true;
				resqueSwarmer.storyFlyTarget = SLOracle.firstChunk.pos;
				if (Custom.DistLess(resqueSwarmer.firstChunk.pos, SLOracle.firstChunk.pos, 30f))
				{
					if (room.game.IsStorySession)
					{
						room.game.GetStorySession.saveState.miscWorldSaveData.moonRevived = true;
					}
					resqueSwarmer.firstChunk.pos = SLOracle.firstChunk.pos;
					SLOracle.firstChunk.vel.y += 2f;
					SLOracleSwarmer sloracleSwarmer = new(new AbstractPhysicalObject(room.world, AbstractPhysicalObject.AbstractObjectType.SLOracleSwarmer, null, room.GetWorldCoordinate(resqueSwarmer.firstChunk.pos), room.game.GetNewID()), room.world)
					{
						affectedByGravity = 0f
					};
					room.abstractRoom.entities.Add(sloracleSwarmer.abstractPhysicalObject);
					sloracleSwarmer.firstChunk.HardSetPosition(resqueSwarmer.firstChunk.pos);
					room.AddObject(sloracleSwarmer);
					SLOracle.mySwarmers.Add(sloracleSwarmer);
					if (ModManager.MMF)
					{
						(room.game.session as StoryGameSession).RemovePersistentTracker(resqueSwarmer.abstractPhysicalObject);
					}
					resqueSwarmer.Destroy();
					room.PlaySound(SoundID.Moon_Wake_Up_Green_Swarmer_Flash, resqueSwarmer.firstChunk, false, 1f, 1f);
					room.AddObject(new ElectricDeath.SparkFlash(resqueSwarmer.firstChunk.pos, 300f));
					NextPhase();
					resqueSwarmer = null;
					return;
				}
			}
			else if (phase == Phase.Rumble)
			{
				room.ScreenMovement(new Vector2?(SLOracle.firstChunk.pos), new Vector2(0f, 0f), Mathf.Min(Custom.LerpMap((float)inPhaseCounter, 140f, 420f, 0f, 1.5f, 1.2f), Custom.LerpMap((float)inPhaseCounter, 560f, 620f, 1.5f, 0f)));
				float num = Mathf.Clamp01(Mathf.Sin(Mathf.InverseLerp(400f, 600f, (float)inPhaseCounter) * 3.1415927f));
				float num2 = Mathf.Sin(Mathf.InverseLerp(300f, 620f, (float)inPhaseCounter) * 3.1415927f);
				room.gravity = 1f - 0.8f * num;
				if (num > 0f)
				{
					for (int k = 0; k < room.physicalObjects.Length; k++)
					{
						for (int l = 0; l < room.physicalObjects[k].Count; l++)
						{
							for (int m = 0; m < room.physicalObjects[k][l].bodyChunks.Length; m++)
							{
								BodyChunk bodyChunk = room.physicalObjects[k][l].bodyChunks[m];
								bodyChunk.vel.y += Mathf.Pow(num, 3f) * 0.4f * UnityEngine.Random.value * Mathf.InverseLerp(500f, 270f, room.physicalObjects[k][l].bodyChunks[m].pos.y);
							}
						}
					}
					if (UnityEngine.Random.value < num)
					{
						for (int n = 0; n < room.game.Players.Count; n++)
						{
							if (room.game.Players[n].realizedCreature != null && room.game.Players[n].realizedCreature.room == room && (room.game.Players[n].realizedCreature as Player).bodyChunks[1].ContactPoint.y < 0)
							{
								(room.game.Players[n].realizedCreature as Player).standing = false;
								(room.game.Players[n].realizedCreature as Player).Stun(12);
								(room.game.Players[n].realizedCreature as Player).bodyChunks[1].vel.y = 6f;
							}
						}
					}
				}
				if (num2 > 0f)
				{
					float num3 = Mathf.Lerp(400f, 30f, num2);
					Vector2 moonTargetPos = (SLOracle.oracleBehavior as MDOracleBehaviorHasMark).BaseGetToPos + new Vector2(0, 20f);
					if (!Custom.DistLess(SLOracle.bodyChunks[1].pos, moonTargetPos, num3))
					{
						Vector2 a = Custom.DirVec(SLOracle.bodyChunks[1].pos, moonTargetPos) * (Vector2.Distance(SLOracle.bodyChunks[1].pos, moonTargetPos) - num3);
						SLOracle.bodyChunks[1].pos += a * 0.1f;
						SLOracle.bodyChunks[1].vel += a * 0.1f;
					}
				}
				if (inPhaseCounter == 300)
				{
					room.PlaySound(SoundID.Broken_Anti_Gravity_Switch_On, 0f, 1f, 1f);
					SLOracle.room.AddObject(new MDOraclePanicDisplay(SLOracle));
				}
				if (inPhaseCounter == 560)
				{
					room.PlaySound(SoundID.Broken_Anti_Gravity_Switch_Off, 0f, 1f, 1f);
				}
				if (inPhaseCounter > 620)
				{
					room.gravity = 1f;
					NextPhase();
					return;
				}
			}
			else if (phase == Phase.Booting)
			{
				if (inPhaseCounter > 90)
				{
					if (bootLabel == null)
					{
						Futile.atlasManager.LoadAtlasFromTexture("bootLabel1", Resources.Load("Atlases/bootLabel1") as Texture2D, true);
						Futile.atlasManager.LoadAtlasFromTexture("bootLabel2", Resources.Load("Atlases/bootLabel2") as Texture2D, true);
						bootLabel = new BootLabel(room, new Vector2(311f, 160f));
						room.AddObject(bootLabel);
						room.PlaySound(SoundID.SS_AI_Text_Blink, 0f, 1f, 1f);
					}
					if (inPhaseCounter == 182)
					{
						bootLabel.red = true;
						return;
					}
					if (inPhaseCounter == 224)
					{
						bootLabel.kill = true;
						return;
					}
					if (inPhaseCounter > 238)
					{
						room.ScreenMovement(new Vector2?(SLOracle.firstChunk.pos), new Vector2(0f, 0f), 0.3f);
						NextPhase();
						bootLabel = null;
						return;
					}
				}
			}
			else if (phase == Phase.SwarmersEnter)
			{
				for (int num4 = 0; num4 < SLOracle.mySwarmers.Count; num4++)
				{
					if (UnityEngine.Random.value < 0.033333335f && UnityEngine.Random.value < (SLOracle.mySwarmers[num4] as SLOracleSwarmer).blackMode && UnityEngine.Random.value < Mathf.InverseLerp(230f, 70f, (float)inPhaseCounter))
					{
						room.AddObject(new WaterDrip(SLOracle.mySwarmers[num4].firstChunk.pos, SLOracle.mySwarmers[num4].firstChunk.vel, true));
					}
				}
				if (inPhaseCounter == 20)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 32)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 63)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 76)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 82)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 88)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				else if (inPhaseCounter == 91)
				{
					SwarmerEnterRoom(new IntVector2(24, 33));
				}
				if (inPhaseCounter > 150)
				{
					bool anyBlackNeurons = false;
					for (int num5 = 0; num5 < SLOracle.mySwarmers.Count; num5++)
					{
						if ((SLOracle.mySwarmers[num5] as SLOracleSwarmer).blackMode == 1f && (UnityEngine.Random.value < 0.02f || inPhaseCounter > 300))
						{
							(SLOracle.mySwarmers[num5] as SLOracleSwarmer).blackMode -= 0.0011111111f;
						}
						if ((SLOracle.mySwarmers[num5] as SLOracleSwarmer).blackMode > 0f)
						{
							anyBlackNeurons = true;
						}
					}
					if (!anyBlackNeurons)
					{
						NextPhase();
						return;
					}
				}
			}
			else if (phase == Phase.GetMark)
			{
				if (inPhaseCounter == 6)
				{
					PingSwarmer(0);
					return;
				}
				if (inPhaseCounter == 47)
				{
					PingSwarmer(1);
					return;
				}
				if (inPhaseCounter == 56)
				{
					PingSwarmer(2);
					return;
				}
				if (inPhaseCounter == 71)
				{
					PingSwarmer(3);
					return;
				}
				if (inPhaseCounter == 89)
				{
					PingSwarmer(4);
					return;
				}
				if (inPhaseCounter == 90)
				{
					PingSwarmer(5);
					return;
				}
				if (inPhaseCounter == 95)
				{
					PingSwarmer(6);
					return;
				}
				if (inPhaseCounter == 112)
				{
					PingSwarmer(7);
					return;
				}
				if (inPhaseCounter > 190)
				{
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).State.neuronsLeft = SLOracle.mySwarmers.Count;
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).State.likesPlayer = 0.6f;
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).State.playerEncounters = 0;
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).State.playerEncountersWithMark = 0;
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).stillWakingUp = true;
					NextPhase();
					return;
				}
			}
			else if (phase == Phase.MoonWakesUp)
			{
				SLOracle.health = Mathf.InverseLerp(80f, 200f, (float)inPhaseCounter) * Mathf.InverseLerp(0f, 5f, (float)(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).State.neuronsLeft);
				SLOracle.firstChunk.vel += Custom.RNV() * 2f * UnityEngine.Random.value * Mathf.Sin(Mathf.InverseLerp(0f, 220f, (float)inPhaseCounter) * 3.1415927f);
				SLOracle.bodyChunks[1].vel += Custom.RNV() * 2f * UnityEngine.Random.value * Mathf.Sin(Mathf.InverseLerp(0f, 220f, (float)inPhaseCounter) * 3.1415927f);
				if (inPhaseCounter > 280)
				{
					(SLOracle.oracleBehavior as MDOracleBehaviorHasMark).stillWakingUp = false;
					NextPhase();
					return;
				}
			}
			else if (phase == Phase.Done)
			{
				if (room.roomSettings.ambientSounds.Find(x => x.sample == "rwtw_ar_synthhell.ogg") is AmbientSound droneSound)
				{
					float minVolume = 0.05f;
					droneSound.volume = Mathf.Max(minVolume, droneSound.volume - 0.005f);
				}
				if (inPhaseCounter >= 40)
				{
					if (room.game.manager.musicPlayer != null)
					{
						if (room.roomSettings.triggers.Find(trigger => trigger.tEvent is MusicEvent)?.tEvent is MusicEvent musicEvent)
						{
							room.game.manager.musicPlayer.FadeOutAllSongs(0f);
							room.game.manager.musicPlayer.GameRequestsSong(musicEvent);
							Destroy();
						}
					}
				}
			}
			return;
		}
		if (resqueSwarmer != null)
		{
			NextPhase();
			return;
		}
		else
		{
			resqueSwarmer = room.updateList.Find(item => item is NSHSwarmer) as NSHSwarmer;
		}
	}
}

internal class MDOraclePanicDisplay : UpdatableAndDeletable
{
	private Oracle oracle;
	private int[] timings;
	public int timer;

	public MDOraclePanicDisplay(Oracle oracle)
	{
		this.oracle = oracle;
		timings =
			[
				80,
				150,
				200,
				480
			];
	}
	public override void Update(bool eu)
	{
		base.Update(eu);
		timer++;
		if (timer == 1)
		{
			if (oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.DarkenLights) == null)
			{
				oracle.room.roomSettings.effects.Add(new RoomSettings.RoomEffect(RoomSettings.RoomEffect.Type.DarkenLights, 0f, false));
			}
			if (oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Darkness) == null)
			{
				oracle.room.roomSettings.effects.Add(new RoomSettings.RoomEffect(RoomSettings.RoomEffect.Type.Darkness, 0f, false));
			}
			if (oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Contrast) == null)
			{
				oracle.room.roomSettings.effects.Add(new RoomSettings.RoomEffect(RoomSettings.RoomEffect.Type.Contrast, 0f, false));
			}
		}
		if (timer < timings[0])
		{
			float t = (float)timer / (float)timings[0];
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.DarkenLights).amount = Mathf.Lerp(0f, 1f, t);
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Darkness).amount = Mathf.Lerp(0f, 0.4f, t);
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Contrast).amount = Mathf.Lerp(0f, 0.3f, t);
		}
		if (timer == timings[0])
		{
			oracle.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Moon_Panic_Attack, 0f, 0.35f, 0.7f);
			for (int i = 0; i < oracle.room.game.cameras.Length; i++)
			{
				if (oracle.room.game.cameras[i].room == oracle.room && !oracle.room.game.cameras[i].AboutToSwitchRoom)
				{
					oracle.room.game.cameras[i].ScreenMovement(null, Vector2.zero, 15f);
				}
			}
		}
		if (timer > timings[1] && timer < timings[2] && timer % 16 == 0)
		{
			oracle.room.ScreenMovement(null, new Vector2(0f, 0f), 2.5f);
			for (int j = 0; j < 6; j++)
			{
				if (UnityEngine.Random.value < 0.12f)
				{
					oracle.room.AddObject(new OraclePanicDisplay.PanicIcon(new Vector2(UnityEngine.Random.Range(230f, 740f), UnityEngine.Random.Range(150f, 620f))));
				}
			}
		}
		if (timer >= timings[2] && timer <= timings[3])
		{
			oracle.room.ScreenMovement(null, new Vector2(0f, 0f), 1f);
		}
		if (timer > timings[3])
		{
			float t2 = (float)(timer - timings[3]) / (float)timings[0];
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.DarkenLights).amount = Mathf.Lerp(1f, 0f, t2);
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Darkness).amount = Mathf.Lerp(0.4f, 0f, t2);
			oracle.room.roomSettings.GetEffect(RoomSettings.RoomEffect.Type.Contrast).amount = Mathf.Lerp(0.3f, 0f, t2);
		}
		if (timer == timings[3] + timings[0])
		{
			Destroy();
		}
	}
}