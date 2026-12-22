using System;
using Microsoft.Xna.Framework;
using Paris.Engine;
using Paris.Engine.Physic;
using Paris.Game.Actor;
using Paris.Game.Camera;
using Paris.Game.Combat;

// Enemies that count on a 480 view (see ParisEngine.Aspect.mm.cs)
namespace Paris.Game.Combat
{
	// Ranged enemies attack from a slot 224 px from the player, half of 480 less a 16 px margin
	// A narrow view has no room for it on either side, so distances shrink with the view
	static class MCICombat
	{
		private const float slotReach = 24f;   // slots add half the player's width and the default reach

		public static float Scale
		{
			get { return MCIAspect.Narrow ? (MCIAspect.Width * 0.5f - 16f) / (MCIAspect.BaseWidth * 0.5f - 16f) : 1f; }
		}

		public static float SlotOffset(float offset)
		{
			return (offset + slotReach) * Scale - slotReach;
		}
	}

	class patch_AttackSlot : AttackSlot
	{
		public patch_AttackSlot(CombatRing ring, int priority, float dirX, CombatRingSlotID id, float offset, CombatRingLayer layer)
			: base(ring, priority, dirX, id, offset, layer) { }

		public extern float orig_get_Offset();
		public new float Offset
		{
			get { return (this.Layer == CombatRingLayer.Close) ? orig_get_Offset() : MCICombat.SlotOffset(orig_get_Offset()); }
		}
	}

	class patch_WaitSlot : WaitSlot
	{
		public patch_WaitSlot(CombatRing ring, int priority, Vector2 offset, CombatRingSlotID id, CombatRingLayer layer)
			: base(ring, priority, offset, id, layer) { }

		public extern Vector3 orig_get_Offset();
		public new Vector3 Offset
		{
			get
			{
				Vector3 offset = orig_get_Offset();
				offset.X *= MCICombat.Scale;
				return offset;
			}
		}
	}
}

namespace Paris.Game.Data
{
	// Attacks with a limited reach pick the slots it covers, which have moved
	class patch_EnemyAttackSettings : EnemyAttackSettings
	{
		public extern void orig_Setup(Character character, int internalIndex, bool isRanged);
		public new void Setup(Character character, int internalIndex, bool isRanged)
		{
			orig_Setup(character, internalIndex, isRanged);
			if (!MCIAspect.Narrow || (isRanged && !this.HasLimitedReachProjectile))
			{
				return;
			}
			GameSettings settings = GameSettings.Singleton;
			CombatRingLayer layers = CombatRingLayer.None;
			if (this.MCI_Reaches(MCICombat.SlotOffset(settings.CombatRingSlotFarOffset)))
			{
				layers |= CombatRingLayer.Far;
			}
			if (this.MCI_Reaches(MCICombat.SlotOffset(settings.CombatRingSlotMediumOffset)))
			{
				layers |= CombatRingLayer.Medium;
			}
			if (this.MCI_Reaches(settings.CombatRingSlotCloseOffset))
			{
				layers |= CombatRingLayer.Close;
			}
			this.AvailableLayers = (layers != CombatRingLayer.None) ? layers : CombatRingLayer.Close;
		}

		// Stock's test, 32 px of slack included
		private bool MCI_Reaches(float offset)
		{
			return this.Reach.X - 32f < offset && this.Reach.X + this.Reach.Width + 32f >= offset;
		}
	}
}

namespace Paris.Game.Actor
{
	class patch_Enemy : Enemy
	{
		private bool mci_waitingForView;

		// Enemies are copies of a template read through this, so scale theirs and not the template's
		public extern int orig_get_RangeAttackMinimumDistance();
		public extern void orig_set_RangeAttackMinimumDistance(int value);
		public new int RangeAttackMinimumDistance
		{
			get { return (int)(orig_get_RangeAttackMinimumDistance() * (this.Initialized ? MCICombat.Scale : 1f)); }
			set { orig_set_RangeAttackMinimumDistance(value); }
		}

		public extern void orig_Reset();
		public override void Reset()
		{
			this.mci_waitingForView = false;
			orig_Reset();
		}

		public extern void orig_Tick(float deltaTime);
		public override void Tick(float deltaTime)
		{
			this.MCI_WaitForView();
			orig_Tick(deltaTime);
			this.MCI_WaitForView();
		}

		// Stock snaps an enemy that collides with the camera to the screen's edge, or kills it, if
		// it's out of view; bosses, strafers and spawned enemies collide from the start
		// Let those walk in first
		public void MCI_WaitForView()
		{
			if (!MCIAspect.Narrow || this.IsDead || this.Scene == null || this.Scene.CurrentCamera == null)
			{
				return;
			}
			if ((this.BodyComponent.CollisionMask & CollisionFlag.CAMERA) == 0)
			{
				if (this.mci_waitingForView && this.CanCollideWithCamera && this.IsFullyOnScreen)
				{
					this.BodyComponent.CollisionMask |= CollisionFlag.CAMERA;
					this.mci_waitingForView = false;
				}
				return;
			}
			this.mci_waitingForView = false;
			if (this.IsInStateKO || this.GrabInstigator != null)
			{
				return;
			}
			Rectangle view = this.Scene.CurrentCamera.GetScreenZone();
			Rectangle body = this.BodyComponent.GetCollisionAtWorldPos();
			if (body.Right > view.Left && body.Left < view.Right)
			{
				return;
			}
			bool inRoom = Math.Abs(this.Position.X - (view.X + view.Width * 0.5f)) <= MCIAspect.BaseWidth * 0.5f;
			BeatEmUpCamera camera = this.Scene.CurrentCamera as BeatEmUpCamera;
			if (!inRoom && camera != null && camera.CameraBlock != null)
			{
				Rectangle room = camera.CameraBlock.ZoneAtWorldPos;
				inRoom = this.Position.X >= room.Left && this.Position.X <= room.Right;
			}
			if (inRoom)
			{
				this.BodyComponent.CollisionMask &= ~CollisionFlag.CAMERA;
				this.mci_waitingForView = true;
			}
		}
	}

	class patch_EnemySpawner : EnemySpawner
	{
		public extern void orig_SetupObject(Enemy spawnObject, bool horizontalFlipped);
		public new void SetupObject(Enemy spawnObject, bool horizontalFlipped)
		{
			orig_SetupObject(spawnObject, horizontalFlipped);
			((patch_Enemy)spawnObject).MCI_WaitForView();
		}
	}

	class patch_EnemySpawnerComplex : EnemySpawnerComplex
	{
		public extern void orig_SetupObject(Enemy spawnObject, bool horizontalFlipped);
		public new void SetupObject(Enemy spawnObject, bool horizontalFlipped)
		{
			orig_SetupObject(spawnObject, horizontalFlipped);
			((patch_Enemy)spawnObject).MCI_WaitForView();
		}
	}

	// A hazard in view warns with a marker on the ground, one out of view with an arrow
	// Show the marker for the rest of the room too; the arrow needs a body, and not all have one
	class patch_Hazard : Hazard
	{
		protected extern bool orig_TrySetupWarning();
		protected override bool TrySetupWarning()
		{
			if (MCIAspect.Narrow && this.Active && this.UsePreemptiveWarning && this.Scene != null && this.Scene.CurrentCamera != null)
			{
				Rectangle view = this.Scene.CurrentCamera.GetScreenZone();
				view.Inflate((int)MCIAspect.Delta, 0);
				if (view.Contains((int)this.Position.X, (int)this.Position.Y))
				{
					this._warning.PlayOnGround();
					this._warning.Visible = true;
					return true;
				}
			}
			return orig_TrySetupWarning();
		}
	}

	// MODOK flies to a corner of his room, armored until he gets there
	// One out of view leaves him pushing against the edge, so stop him there
	class patch_Modok : Modok
	{
		private ModokPosition _nextPosition;

		private Vector2? mci_stoppedShortOf;

		public extern void orig_StartMoveToPosition();
		public new void StartMoveToPosition()
		{
			this.mci_stoppedShortOf = null;
			orig_StartMoveToPosition();
		}

		public extern bool orig_UpdateMoveToPosition();
		public new bool UpdateMoveToPosition()
		{
			Vector2 goal = this.GetDestinationFromPosition(this._nextPosition);
			if (this.mci_stoppedShortOf == goal)
			{
				return true;
			}
			this.mci_stoppedShortOf = null;
			if (orig_UpdateMoveToPosition())
			{
				return true;
			}
			float edge = this.BodyComponent.CameraCollision.X;
			if (MCIAspect.Narrow && edge != 0f && Math.Sign(goal.X - this.Position.X) == -Math.Sign(edge))
			{
				this.BodyComponent.Displacement.ResetSpeed();
				this.mci_stoppedShortOf = goal;
				return true;
			}
			return false;
		}
	}

	// Hela backs off to the far side of her room and does nothing while that spot is out of view
	// Keep it in view as the camera moves
	class patch_Hela : Hela
	{
		protected extern Vector2 orig_GetMovePosition(bool aimTargetY);
		protected new Vector2 GetMovePosition(bool aimTargetY)
		{
			return this.MCI_InView(orig_GetMovePosition(aimTargetY));
		}

		private extern void orig_FollowHelBladesTarget();
		private void FollowHelBladesTarget()
		{
			this.MCI_KeepDestinationInView();
			orig_FollowHelBladesTarget();
		}

		protected extern void orig_StateSeeking(FSM.StateStep stateStep, float deltaTime);
		protected override void StateSeeking(FSM.StateStep stateStep, float deltaTime)
		{
			if (stateStep == FSM.StateStep.Tick)
			{
				this.MCI_KeepDestinationInView();
			}
			orig_StateSeeking(stateStep, deltaTime);
		}

		private void MCI_KeepDestinationInView()
		{
			if (!this.HasAuthority || !this._movementComponent.SeekDestination.HasValue)
			{
				return;
			}
			Vector2 dest = this._movementComponent.SeekDestination.Value;
			Vector2 inView = this.MCI_InView(dest);
			if (inView != dest)
			{
				this.SetSeekDestination(inView);
			}
		}

		private Vector2 MCI_InView(Vector2 pos)
		{
			if (MCIAspect.Narrow)
			{
				Rectangle view = this.Scene.CurrentCamera.GetScreenZone();
				Rectangle body = this.BodyComponent.CollisionRect;
				pos.X = MathHelper.Clamp(pos.X, view.Left - body.Left + 2f, view.Right - body.Right - 2f);
			}
			return pos;
		}
	}
}
