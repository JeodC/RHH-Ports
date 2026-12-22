using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod;
using Paris.Engine;
using Paris.Engine.Audio;
using Paris.Engine.Controller;
using Paris.Engine.Cutscenes;
using Paris.Engine.Data;
using Paris.Engine.DialogSystem;
using Paris.Engine.Gameplay;
using Paris.Engine.Graphics;
using Paris.Engine.Graphics.Animations;
using Paris.Engine.Graphics.Font;
using Paris.Engine.Input;
using Paris.Engine.Localisation;
using Paris.Engine.Menu;
using Paris.Engine.Menu.Control;
using Paris.Engine.Player;
using Paris.Engine.Scene;
using Paris.Game.Camera;
using Paris.Game.Menu.Control;
using Paris.Game.System;

// Game.exe side of the aspect ratio support (see ParisEngine.Aspect.mm.cs)
namespace Paris.Game.Camera
{
	class patch_BeatEmUpCamera : BeatEmUpCamera
	{
		private ICutsceneController _currentCutscene;

		// Arenas center the camera on the room, and between them it follows a path
		// Both were laid out for 480, so let a narrower view turn to the players
		protected extern void orig_UpdateTargetPosition(float deltaTime, bool reset);
		protected override void UpdateTargetPosition(float deltaTime, bool reset)
		{
			orig_UpdateTargetPosition(deltaTime, reset);
			if (!MCIAspect.Narrow)
			{
				return;
			}
			Vector2 view = this.Size / this.Zoom;
			Rectangle zone = (this.CameraBlock != null) ? this.CameraBlock.ZoneAtWorldPos : Rectangle.Empty;
			if (this.InCutscene)
			{
				if (!this._currentCutscene.TakeoverCamera)
				{
					float left = (zone.Width > view.X) ? zone.Left : this._destPosition.X - MCIAspect.HalfDelta;
					float right = (zone.Width > view.X) ? zone.Right : left + MCIAspect.BaseWidth;
					this._destPosition.X = this.MCI_FrameBoss(this._destPosition.X, left, right);
				}
				return;
			}
			if (this.Targets.Count == 0)
			{
				return;
			}
			if (this.Waypoints != null)
			{
				this.MCI_LeanOffPath(view, zone);
			}
			else if (zone.Width > view.X + 1f)
			{
				this.UpdateGroupTargetPosition(deltaTime, reset);
				Vector3 dest = this._destPosition;
				dest.X = MathHelper.Clamp(this._groupTargetPosition.X - view.X * 0.5f, zone.Left, zone.Right - view.X);
				dest.Y = (zone.Height > view.Y)
					? MathHelper.Clamp(this._groupTargetPosition.Y - view.Y * 0.5f, zone.Top, zone.Bottom - view.Y)
					: zone.Center.Y - view.Y * 0.5f;
				this._destPosition = dest;
			}
		}

		// The base stands still while a cutscene has the camera; slide its shot over to the boss
		public extern void orig_UpdatePosition(float deltaTime);
		public override void UpdatePosition(float deltaTime)
		{
			orig_UpdatePosition(deltaTime);
			if (!this.InCutscene || !this._currentCutscene.TakeoverCamera)
			{
				this.mci_inShot = false;
				this.mci_shotLean = 0f;
				return;
			}
			if (!MCIAspect.Narrow || (!this.mci_inShot && this.CameraBlock == null))
			{
				return;
			}
			float rest = this.mci_inShot ? this.Position.X - this.mci_shotLean : this.Position.X;
			float left = this.mci_inShot ? rest - MCIAspect.HalfDelta : this.CameraBlock.ZoneAtWorldPos.Center.X - MCIAspect.BaseWidth * 0.5f;
			float x = this.MCI_FrameBoss(rest, left, left + MCIAspect.BaseWidth);
			float dx = (x - this.Position.X) * Math.Min(1f, 4f * deltaTime);
			this.mci_shotLean += dx;
			this.Position += new Vector3(dx, 0f, 0f);
		}

		// Phoenix, Phyla-Vell and Silver Surfer are freed after their fights, in their playable sprites
		private static bool MCI_IsBoss(string path)
		{
			return path != null && (path.Contains("Bosses") || path.Contains("Players") || path.Contains("Phyla"));
		}

		// The view's left edge with the cutscene's bosses in the middle, or x while there's none
		// left and right are the edges of what a 480 view would have shown
		private float MCI_FrameBoss(float x, float left, float right)
		{
			CutscenePlayer player = this._currentCutscene as CutscenePlayer;
			if (player == null || player.Cutscene == null)
			{
				return x;
			}
			float min = float.MaxValue;
			float max = float.MinValue;
			foreach (CutsceneCast item in player.Cutscene.Casting)
			{
				BasicGameObjectCutsceneCast cast = item as BasicGameObjectCutsceneCast;
				GameObject2d obj = (cast != null) ? cast.GameObject : null;
				if (obj != null && obj.Active && cast.IsVisible && obj.Position.X > left && obj.Position.X < right
					&& MCI_IsBoss(cast.AnimationSetPath))
				{
					min = Math.Min(min, obj.Position.X);
					max = Math.Max(max, obj.Position.X);
				}
			}
			if (min > max)
			{
				return x;
			}
			float boss = (min + max) * 0.5f;
			float half = this.Size.X / this.Zoom * 0.5f;

			// Leave the nearest player on screen if the boss still fits, or its edge pushes them along
			float near = float.MaxValue;
			foreach (GameObject2d target in this.Targets)
			{
				float d = target.Position.X - boss;
				if (target.Active && target.ShouldCameraTarget && Math.Abs(d) < Math.Abs(near))
				{
					near = d;
				}
			}
			float center = boss;
			if (Math.Abs(near) < 2f * half)
			{
				float reach = Math.Max(0f, Math.Abs(near) - (half - 30f));
				// Several bosses and a player can be too far apart; cut into both sides alike
				float over = Math.Max(0f, reach + (max - min) * 0.5f - (half - 30f));
				center += Math.Sign(near) * Math.Min(reach - over * 0.5f, half - 48f);
			}
			return MathHelper.Clamp(center - half, left, Math.Max(left, right - 2f * half));
		}

		// Up to the edges a 480 view would have shown
		// The path can stop short of a room's exit; a room's edges hold that view in place
		private void MCI_LeanOffPath(Vector2 view, Rectangle zone)
		{
			const float slack = 40f;   // the path keeps up with the players on flat ground
			const float half = MCIAspect.BaseWidth * 0.5f;
			Vector3 dest = this._destPosition;
			float center = dest.X + view.X * 0.5f;
			if (zone.Width >= MCIAspect.BaseWidth)
			{
				center = MathHelper.Clamp(center, zone.Left + half, zone.Right - half);
			}
			float off = this._groupTargetPosition.X - center;
			float lean = Math.Sign(off) * Math.Max(0f, Math.Abs(off) - slack);
			dest.X = center - view.X * 0.5f + MathHelper.Clamp(lean, -MCIAspect.HalfDelta, MCIAspect.HalfDelta);
			if (zone.Width > view.X)
			{
				dest.X = MathHelper.Clamp(dest.X, zone.Left, zone.Right - view.X);
			}
			this._destPosition = dest;
		}
	}
}

namespace Paris.Game.Triggers
{
	// patch_CameraBlockTrigger already exists in Game.MCIPatches.mm.cs
	[MonoModPatch("Paris.Game.Triggers.CameraBlockTrigger")]
	class patch_CameraBlockTrigger_Aspect : CameraBlockTrigger
	{
		private float _localTimer;
		private float _midPointRatio;
		private bool _isAutoScrollLevel;
		private WaypointContainer _waypointContainer;

		// A room without a size is as big as the screen
		// Keep it 480 wide, or the enemies placed in the rest of it are out of reach
		public extern Rectangle orig_get_Zone();
		public new Rectangle Zone
		{
			get
			{
				Rectangle zone = orig_get_Zone();
				if (MCIAspect.Narrow && this.InstanceZone.IsEmpty)
				{
					zone.Width = (int)MCIAspect.BaseWidth;
				}
				return zone;
			}
		}

		// How far the camera follows its path inside a room: as far as a view fits in there
		// Some paths end where a 480 view does, and the limits aren't found beyond that
		[MonoModReplace]
		private void FindCamBlockZoneLimits()
		{
			Rectangle zone = this.ZoneAtWorldPos;
			Vector2 half = new Vector2(MCIAspect.BaseWidth, EngineSettings.Singleton.GameResolution.Y) * 0.5f;
			this.PathMin = 1f;
			this.PathMax = -1f;
			foreach (float x in new float[] { zone.Left + half.X, zone.Right - half.X })
			{
				foreach (float y in new float[] { zone.Top + half.Y, zone.Bottom - half.Y })
				{
					float ratio;
					this._waypointContainer.GetClosestPos(new Vector2(x, y), false, out ratio);
					this.PathMin = Math.Min(this.PathMin, ratio);
					this.PathMax = Math.Max(this.PathMax, ratio);
				}
			}
		}

		// The fight starts once the view fits in the room, which at 480 is when it's centered
		// Wait for the center here too; it leaves the least of the room out of view
		// Past it, start anyway; the camera may stay turned to a player at the far end
		public extern void orig_StateActivating(FSM.StateStep stateStep, float deltaTime);
		public new void StateActivating(FSM.StateStep stateStep, float deltaTime)
		{
			if (stateStep == FSM.StateStep.Tick && MCIAspect.Narrow && this.InstanceZone.IsEmpty && this._localTimer <= 0f
				&& this.HasAuthority && !this.IsManagedManually && !this._isAutoScrollLevel && this.TriggerPoint != TriggeredAt.IgnoreWaypoints)
			{
				BeatEmUpCamera camera = Scene2d.Active.CurrentCamera as BeatEmUpCamera;
				if (camera != null && camera.Waypoints != null
					&& (this._midPointRatio - camera.PathPosRatio) * camera.Waypoints.Length > 12f
					&& Math.Abs(camera.CenterPos.X - this.ZoneAtWorldPos.Center.X) > 12f)
				{
					return;
				}
			}
			orig_StateActivating(stateStep, deltaTime);
		}
	}
}

namespace Paris.Game.Menu
{
	class patch_Options : Options
	{
		private const int MCI_VALUE_OFFSET = 340;

		private OptionSelectionItem _vsync;
		private Texture2D _arrowLeftTexture;
		private Texture2D _arrowRightTexture;

		public extern void orig_SetupOptions(Options.MenuSchemes menuScheme, SelectionMenuControl selectionControl);
		public new void SetupOptions(Options.MenuSchemes menuScheme, SelectionMenuControl selectionControl)
		{
			orig_SetupOptions(menuScheme, selectionControl);
			if (menuScheme == Options.MenuSchemes.MainMenu)
			{
				OptionSelectionItem aspect = new OptionSelectionItem(new LocID(), MCI_VALUE_OFFSET, MenuHelper.GetDefaultTextSelectionStyle());
				aspect.Text = "ASPECT RATIO";
				aspect.ArrowLeftTexture = this._arrowLeftTexture;
				aspect.ArrowRightTexture = this._arrowRightTexture;
				aspect.ArrowLeftColor = GameColors.ArrowLeftColor;
				aspect.ArrowRightColor = GameColors.ArrowRightColor;
				foreach (string name in MCIAspect.ModeNames)
				{
					aspect.AddOption(name);
				}
				aspect.Value = MCIAspect.Mode;
				aspect.OptionChangedCallback = delegate
				{
					MCIAspect.SetMode(aspect.Value);
					MCI_FitValues(selectionControl);
					this.HaveChanged = true;
				};
				selectionControl.Add(aspect, selectionControl.Items.IndexOf(this._vsync) + 1);
			}
			MCI_FitValues(selectionControl);
		}

		// SetupOptions can run before the fonts load, when every value measures 0 wide
		public extern void orig_Show(MenuController controller, SelectionMenuControl selectionControl);
		public new void Show(MenuController controller, SelectionMenuControl selectionControl)
		{
			orig_Show(controller, selectionControl);
			MCI_FitValues(selectionControl);
		}

		// Values are centered 340 px right of the list; pull them in until the widest one fits
		private static void MCI_FitValues(SelectionMenuControl list)
		{
			List<OptionSelectionItem> items = list.Items.OfType<OptionSelectionItem>().ToList();
			int offset = MCI_VALUE_OFFSET;
			if (MCIAspect.Narrow)
			{
				float room = (MCIAspect.Width <= 320f) ? 56f : 64f;
				foreach (OptionSelectionItem item in items)
				{
					room = Math.Max(room, ((patch_OptionSelectionItem)item).MCI_WidestOption() * 0.5f + 18f);
				}
				offset = (int)MathHelper.Clamp(MCIAspect.Width - MCIMenuLayout.LeftMargin - room, 120f, MCI_VALUE_OFFSET);
			}
			foreach (OptionSelectionItem item in items)
			{
				((patch_OptionSelectionItem)item).MCI_SetOptionOffset(offset);
			}
			list.RefreshPositioning();
		}
	}

	// The online panel cuts through the main menu's words; hide the menu while it's open
	class patch_MainMenu : MainMenu
	{
		private SelectionMenuControl _mainMenuSelection;

		public override void Render()
		{
			bool hide = MCIAspect.Narrow && this._mainMenuSelection.Visible && GameContextManager.Singleton.MultiDash.HasFocus;
			if (hide)
			{
				this._mainMenuSelection.Visible = false;
			}
			base.Render();
			if (hide)
			{
				this._mainMenuSelection.Visible = true;
			}
		}
	}

	// PARTY UP is in the bottom-left corner of every menu
	// patch_MultiplayerDash already exists in Game.MCIPatches.mm.cs
	[MonoModPatch("Paris.Game.Menu.MultiplayerDash")]
	class patch_MultiplayerDash_Aspect : MultiplayerDash
	{
		private ButtonControl _onlineState;

		public extern void orig_Render();
		public override void Render()
		{
			bool showing = MCIAspect.Narrow && this._onlineState.Visible && !this.HasFocus;
			if (showing && MCIAspect.PartyUpHidden)
			{
				this._onlineState.Visible = false;
				orig_Render();
				this._onlineState.Visible = true;
				return;
			}
			if (showing && this.Visible)
			{
				MCIAspect.PartyUpDrawn(this._onlineState.GetSelectionZone().Right);
			}
			orig_Render();
		}
	}

	class patch_CharacterSelect : CharacterSelect
	{
		private MenuObject _paletteButtonControl;

		// Stock centers the palette prompt on 180, a chain of parts that drag each other along
		// Anywhere else that scatters them, so place each one
		private extern void orig_UpdatePalettePromptLayout();
		private void UpdatePalettePromptLayout()
		{
			orig_UpdatePalettePromptLayout();
			if (!MCIAspect.Narrow)
			{
				return;
			}
			const int gap = 2;
			int width = -gap;
			for (MenuObject part = this._paletteButtonControl; part != null; part = MCI_Next(part))
			{
				width += part.GetSelectionZone().Width + gap;
			}
			float x = this.MCI_PaletteLeft(width);
			for (MenuObject part = this._paletteButtonControl; part != null; part = MCI_Next(part))
			{
				part.MCI_Place(new Vector3(x, part.Position.Y, part.Position.Z));
				x += part.GetSelectionZone().Width + gap;
			}
		}

		private static MenuObject MCI_Next(MenuObject part)
		{
			return (part.Children.Count > 0) ? (MenuObject)part.Children[0] : null;
		}

		// Between PARTY UP and the right-hand prompts, or in PARTY UP's place if it doesn't fit
		private float MCI_PaletteLeft(int width)
		{
			float lo = MCIAspect.PartyUpRight + 3f;
			float hi = this.ButtonDisplay.MCI_LeftEdge() - 3f;
			if (hi - lo >= width)
			{
				return (int)((lo + hi - width) * 0.5f);
			}
			MCIAspect.HidePartyUp();
			return MCIAspect.CornerMargin;
		}
	}

	class patch_CharacterSelectionPanel
	{
		private MenuTextControl _heroName;
		private CharacterSelectMode _mode;

		// Players side by side have less room for the hero's full name
		public extern void orig_Tick(float deltaTime);
		public void Tick(float deltaTime)
		{
			orig_Tick(deltaTime);
			if (MCIAspect.Narrow && this._mode == CharacterSelectMode.CharacterSelectMenu)
			{
				float room = MCIMenuLayout.HeroPanelSpacing - 2f;
				this._heroName.Scale = 1f;
				float width = this._heroName.GetSize().X;
				if (width > room && PlayerManager.Singleton.Players.Count > 1)
				{
					this._heroName.Scale = room / width;
				}
			}
		}
	}

	// Castle Doom's setup cards are 233 wide, in two columns with the last one below them
	// Stack them in one column instead, with room for the description only below the selected ones
	class patch_FilterAgency : FilterAgency
	{
		private patch_FilterAgencyElement[] _elements;
		private Dictionary<PlayerInfo, byte> _playerSelectionIndices;
		private Dictionary<PlayerInfo, bool> _playersReady;

		public extern void orig_Tick(float deltaTime);
		public override void Tick(float deltaTime)
		{
			orig_Tick(deltaTime);
			if (MCIAspect.Narrow)
			{
				this.MCI_StackCards();
			}
		}

		public extern void orig_PressedUp(PlayerInfo player);
		public override void PressedUp(PlayerInfo player)
		{
			if (MCIAspect.Narrow)
			{
				this.PressedLeft(player);
				return;
			}
			orig_PressedUp(player);
		}

		public extern void orig_PressedDown(PlayerInfo player);
		public override void PressedDown(PlayerInfo player)
		{
			if (MCIAspect.Narrow)
			{
				this.PressedRight(player);
				return;
			}
			orig_PressedDown(player);
		}

		private void MCI_StackCards()
		{
			const float top = 26f;
			const float bottom = 174f;   // the last card, whose description is always in view
			const float full = 62f;
			const float header = 24f;
			int last = this._elements.Length - 1;
			bool[] open = new bool[this._elements.Length];
			open[last] = true;
			foreach (KeyValuePair<PlayerInfo, byte> selection in this._playerSelectionIndices)
			{
				open[selection.Value] |= !this._playersReady[selection.Key];
			}
			int opened = open.Count(x => x) - 1;
			int closed = last - opened;
			float tall = (opened > 0) ? Math.Min(full, (bottom - top - closed * header) / opened) : 0f;
			float small = (closed > 0) ? (bottom - top - opened * tall) / closed : 0f;
			float y = top;
			for (int i = 0; i <= last; i++)
			{
				this._elements[i].MCI_Place((float)Math.Round((MCIAspect.Width - 243f) * 0.5f), (float)Math.Round(y), open[i]);
				y += open[i] ? tall : small;
			}
		}
	}

	[MonoModPatch("Paris.Game.Menu.FilterAgencyElement")]
	class patch_FilterAgencyElement
	{
		private DialogControl _description;

		[MonoModIgnore]
		public extern SubMenuControl get_Control();

		public void MCI_Place(float x, float y, bool open)
		{
			SubMenuControl control = this.get_Control();
			control.MCI_Place(new Vector3(x, y, control.Position.Z));
			this._description.Visible = open;
		}
	}

	// The bonus stabilizers fly to a fixed spot, their count in the centered panel
	class patch_CastleDoomResultsMenu : CastleDoomResultsMenu
	{
		private static Vector2 PALETTE_TO_STABILIZER_MOVE_POS;

		public extern void orig_Init();
		public override void Init()
		{
			orig_Init();
			PALETTE_TO_STABILIZER_MOVE_POS.X = 372f - MCIAspect.HalfDelta;
		}
	}

	// Rows are 440 wide, 16 px in, and draw their button 432 px along
	class patch_MoveListItem : MoveListItem
	{
		private static FontID NAME_FONT;
		private static FontID BUTTON_FONT;
		private NinePatchControl _bg;
		private MoveListInfo _moveInfo;
		private Dialog _extraInfo;

		public patch_MoveListItem(MoveListInfo move) : base(move) { }

		public extern void orig_ctor(MoveListInfo move);
		[MonoModConstructor]
		public void ctor(MoveListInfo move)
		{
			orig_ctor(move);
			if (!MCIAspect.Narrow)
			{
				return;
			}
			int width = (int)MCIAspect.Width - 40;
			int height = 24;
			if (this._moveInfo.ExtraInfo.IsValid)
			{
				// Room for a third line
				this._extraInfo.BoxSize = new Vector2(width - 16, 48f);
				this._extraInfo.Play(this._moveInfo.ExtraInfo.GetString(), null);
				this._extraInfo.GoToEndOfBlock();
				height = 48 + 16 * Math.Max(0, this._extraInfo.LineCount - 1);
			}
			this._bg.Size = new Rectangle(0, 0, width, height);
		}

		[MonoModReplace]
		public new void Render(int offset)
		{
			Renderer r = Renderer.Singleton;
			this._bg.Position = new Vector3(16f, 52 + offset, 0f);
			this._bg.Render();
			r.DrawText(NAME_FONT.GetFontIndex(), this._bg.Position2D + new Vector2(8f, 18f), this._moveInfo.Name.GetString(), new Color(247, 211, 7), Color.Black);
			if (this._moveInfo.Button.IsValid)
			{
				r.DrawTextAligned(BUTTON_FONT.GetFontIndex(), this._bg.Position2D + new Vector2(this._bg.Size.Width - 8f, 18f), this._moveInfo.Button.GetString(), Color.White, Color.Black, Renderer.Alignment.Right);
			}
			if (this._moveInfo.ExtraInfo.IsValid)
			{
				this._extraInfo.Position = this._bg.Position2D + new Vector2(8f, 38f);
				this._extraInfo.Render();
			}
		}
	}

	class patch_LogoScreen : LogoScreen
	{
		private Vector2 _logoPos;
		private Animator2d _animatedLogo;
		private Texture2D _currentLogo;

		// Animated logos have a fixed position
		public extern void orig_LoadNextLogo();
		public new void LoadNextLogo()
		{
			orig_LoadNextLogo();
			if (MCIAspect.Narrow && this._currentLogo == null)
			{
				this._animatedLogo.SetPosition(new Vector2(this._logoPos.X - MCIAspect.HalfDelta, this._logoPos.Y));
			}
		}

		// The FMOD logo draws in a viewport at the screen's top left, off center when there are bars
		// Draw the screen without it, then the logo in the middle of the game area
		public extern void orig_Render();
		public override void Render()
		{
			Texture2D logo = (this.HasCustomRenderPass && !this._animatedLogo.Visible) ? this._currentLogo : null;
			if (logo == null)
			{
				orig_Render();
				return;
			}
			this._currentLogo = null;
			orig_Render();
			this._currentLogo = logo;

			Renderer r = Renderer.Singleton;
			float gameScale = r.GameScale;
			Viewport game = r.CreateDefaultViewPort();
			Vector2 size = new Vector2(logo.Width, logo.Height);
			r.End();
			r.GameScale = 1f;
			r.CurrentProjection = r.GetViewportProjection(game);
			r.Begin(false, Vector2.Zero, game, 1f);
			r.DrawTexture(logo, Vector2.Zero, Vector2.Zero, new Vector2(game.Width, game.Height) * 0.5f, size * (game.Width / 1920f), 0f, size * 0.5f, SpriteEffects.None, Color.White, 1f);
			r.End();
			r.GameScale = gameScale;
			r.SetViewport();
			r.Begin(false, Vector2.Zero);
		}
	}

	class patch_MissionSelect : MissionSelect
	{
		private MenuTextControl _stageName;
		private AnimatedObjectControl _locationIcon;

		// The mission's name is centered left of its picture
		// Move a long one right to keep its start on screen, and shrink it to stop at the picture
		private extern void orig_UpdateStageInfo();
		private void UpdateStageInfo()
		{
			orig_UpdateStageInfo();
			if (!MCIAspect.Narrow)
			{
				return;
			}
			const float margin = 6f;
			float room = this._locationIcon.Position.X - margin * 2f;
			this._stageName.Scale = 1f;
			float width = this._stageName.GetSelectionZone().Width;
			if (width > room)
			{
				this._stageName.Scale = room / width;
				width = room;
			}
			Vector3 pos = this._stageName.InitialPosition;
			pos.X = Math.Max(pos.X, margin + width * 0.5f);
			this._stageName.Position = pos;
		}
	}

	class patch_CreditsMenu : CreditsMenu
	{
		private GroupControl _creditGroup;

		private extern void orig_Setup();
		private void Setup()
		{
			orig_Setup();
			if (!MCIAspect.Narrow)
			{
				return;
			}
			float fit = MCIAspect.Width - 16f;
			foreach (MenuTextControl line in this._creditGroup.Children)
			{
				int width = line.GetSelectionZone().Width;
				if (width > fit)
				{
					line.Scale *= fit / width;
				}
			}
		}
	}

	class patch_HeroLab : HeroLab
	{
		// The counter sits at the right end of the level banner, past the edge
		private extern void orig_SetNextRewardCounter(MenuTextControl nextRewardMenuItem, int current, int max);
		private void SetNextRewardCounter(MenuTextControl nextRewardMenuItem, int current, int max)
		{
			orig_SetNextRewardCounter(nextRewardMenuItem, current, max);
			float over = ((MenuObject)nextRewardMenuItem.Children[0]).GetSelectionZone().Right - (MCIAspect.Width - 4f);
			if (MCIAspect.Narrow && over > 0f)
			{
				MCIMenuLayout.MoveTree(nextRewardMenuItem, new Vector3(-over, 0f, 0f));
			}
		}
	}
}

namespace Paris.Game.Menu.Control
{
	class patch_CharacterSelectionContainer : CharacterSelectionContainer
	{
		private CharacterSelectionPanel[] _panels;
		private ColoredBoxControl _charactersGroup;

		public patch_CharacterSelectionContainer(GameMenu menu, CharacterSelectMode mode) : base(menu, mode) { }

		// The roster's rows of 28 px icons sit 4 px apart and can outgrow the screen
		// Close the gaps toward the center until the longest one fits
		public extern void orig_ctor(GameMenu menu, CharacterSelectMode mode);
		[MonoModConstructor]
		public void ctor(GameMenu menu, CharacterSelectMode mode)
		{
			orig_ctor(menu, mode);
			if (!MCIAspect.Narrow || mode != CharacterSelectMode.CharacterSelectMenu)
			{
				return;
			}
			List<SelectionItem> items = this._panels[0].CharSelection.Items;
			int columns = items.Count(i => i.Position2D.Y == items[0].Position2D.Y);
			float room = MCIAspect.Width - 2f * MCIAspect.CornerMargin - columns * 28f;
			float close = 4f - (float)Math.Floor(room / (columns - 1));
			if (close <= 0f)
			{
				return;
			}
			for (int i = 0; i < items.Count; i++)
			{
				float fromCenter = items[i].Position2D.X + 14f - MCIAspect.Width * 0.5f;
				Vector2 d = new Vector2(-(float)Math.Floor(fromCenter * close / 32f), 0f);
				items[i].Position2D += d;
				MCIMenuLayout.MoveTree((MenuObject)this._charactersGroup.Children[i], new Vector3(d, 0f));
			}
		}
	}

	class patch_OptionSelectionItem : OptionSelectionItem
	{
		private int _optionOffset;
		private List<string> _options;
		private List<LocID> _optionsLocID;

		public patch_OptionSelectionItem(string name, int optionOffset) : base(name, optionOffset) { }

		public void MCI_SetOptionOffset(int offset)
		{
			this._optionOffset = offset;
		}

		public float MCI_WidestOption()
		{
			int font = this.GetCurrentFont(false).GetFontIndex();
			float widest = 0f;
			foreach (string option in this._options.Concat(this._optionsLocID.Select(id => id.GetString())))
			{
				widest = Math.Max(widest, Renderer.Singleton.MeasureString(font, option).X);
			}
			return widest;
		}
	}

	// Each row draws its mapping 368 px from the list
	class patch_InputActionSelectionItem : InputActionSelectionItem
	{
		private float _dotOffsetX;
		private float _mappingOffsetX;

		public patch_InputActionSelectionItem(InputActionID actionID, float dotOffsetX, float mappingOffsetX, TextSelectionItem.TextSelectionStyle style)
			: base(actionID, dotOffsetX, mappingOffsetX, style) { }

		public extern void orig_ctor(InputActionID actionID, float dotOffsetX, float mappingOffsetX, TextSelectionItem.TextSelectionStyle style);
		[MonoModConstructor]
		public void ctor(InputActionID actionID, float dotOffsetX, float mappingOffsetX, TextSelectionItem.TextSelectionStyle style)
		{
			orig_ctor(actionID, dotOffsetX, mappingOffsetX, style);
			this._dotOffsetX -= MCIAspect.Delta;
			this._mappingOffsetX -= MCIAspect.Delta;
		}
	}
}

namespace Paris.Game.HUD
{
	// The equipment panel fills the bottom of a narrow screen, so Castle Doom's gauges hide while it's up
	class patch_EquipmentDescriptionHUD : EquipmentDescriptionHUD
	{
		private MenuObject[] mci_gauges;
		private bool mci_gaugesHidden;

		public patch_EquipmentDescriptionHUD(GameMenu mainHud) : base(mainHud) { }

		public extern void orig_ctor(GameMenu mainHud);
		[MonoModConstructor]
		public void ctor(GameMenu mainHud)
		{
			orig_ctor(mainHud);
			this.mci_gauges = new MenuObject[] { mainHud.GetMenuObjectByName("SiegeGageGroup"), mainHud.GetMenuObjectByName("BatteryGroup") };
		}

		public extern void orig_Start(EquipmentID equipmentID);
		public new void Start(EquipmentID equipmentID)
		{
			orig_Start(equipmentID);
			// Between them there's room for the panel from 420
			if (MCIAspect.Width < 420f)
			{
				this.MCI_HideGauges(true);
			}
		}

		public extern void orig_Reset();
		public new void Reset()
		{
			orig_Reset();
			if (this.mci_gaugesHidden)
			{
				this.MCI_HideGauges(false);
			}
		}

		private void MCI_HideGauges(bool hide)
		{
			this.mci_gaugesHidden = hide;
			foreach (MenuObject gauge in this.mci_gauges)
			{
				gauge.Visible = !hide;
			}
		}
	}

	class patch_MainHUD : MainHUD
	{
		private AnimatedObjectControl _goArrowAnim;
		private float _goArrowDefaultXPosition;
		private GameMenu _hud;
		private GroupControl _challengesOverview;
		private GroupControl _customGameOverview;
		private NinePatchControl _customGameBackground;
		private GroupControl _castleDoomGameOverview;
		private NinePatchControl _castleDoomGameBackground;
		private SelectionMenuControl _pauseMenuSelection;

		private GroupControl mci_overview;

		// The pause menu shows the challenges, modifiers or equipment beside its list
		// They don't fit together, so the button Mission Select uses for challenges swaps them
		private extern void orig_StatePaused(FSM.StateStep stateStep, float deltaTime);
		private void StatePaused(FSM.StateStep stateStep, float deltaTime)
		{
			orig_StatePaused(stateStep, deltaTime);
			if (stateStep == FSM.StateStep.Constructor && MCIAspect.Narrow)
			{
				GameObject2d panel = null;
				if (this._challengesOverview.Visible)
				{
					this.mci_overview = this._challengesOverview;
					panel = this._challengesOverview;
				}
				else if (this._customGameOverview.Visible)
				{
					this.mci_overview = this._customGameOverview;
					panel = this._customGameBackground;
				}
				else if (this._castleDoomGameOverview.Visible)
				{
					this.mci_overview = this._castleDoomGameOverview;
					panel = this._castleDoomGameBackground;
				}
				if (panel != null)
				{
					this.ButtonDisplay.SetLocID(MenuButtons.MenuActionX, ((MenuTextControl)panel.GetChildObject("MenuTextControl")).Text);
					this.MCI_ShowOverview(false);
				}
			}
			else if (stateStep == FSM.StateStep.Destructor && this.mci_overview != null)
			{
				this.mci_overview = null;
				this.ButtonDisplay.ActiveButtons = MenuButtons.Accept | MenuButtons.Cancel;
				this.ButtonDisplay.RefreshLayout();
			}
		}

		private void MCI_ShowOverview(bool show)
		{
			this.mci_overview.Visible = show;
			this._pauseMenuSelection.Visible = !show;
			this._hud.Focus = show ? null : this._pauseMenuSelection;
			this.ButtonDisplay.ActiveButtons = MenuButtons.Cancel | MenuButtons.MenuActionX | (show ? MenuButtons.None : MenuButtons.Accept);
			this.ButtonDisplay.RefreshLayout();
		}

		private bool MCI_OverviewShown()
		{
			return this.mci_overview != null && this.mci_overview.Visible;
		}

		public override void MenuActionX()
		{
			base.MenuActionX();
			if (this.mci_overview != null)
			{
				this.MCI_ShowOverview(!this.mci_overview.Visible);
				AudioManagerBase.Singleton.PlaySound(MenuSettings.Singleton.MenuConfirmSound);
			}
		}

		public extern void orig_Accept();
		public override void Accept()
		{
			if (!this.MCI_OverviewShown())
			{
				orig_Accept();
			}
		}

		public extern void orig_Cancel();
		public override void Cancel()
		{
			if (this.MCI_OverviewShown())
			{
				this.MCI_ShowOverview(false);
				AudioManagerBase.Singleton.PlaySound(MenuSettings.Singleton.MenuExitSound);
				return;
			}
			orig_Cancel();
		}

		// The GO arrow springs back to where Init found it, before the layout moved it
		public extern void orig_Reset();
		public override void Reset()
		{
			orig_Reset();
			this._goArrowDefaultXPosition = this._goArrowAnim.InitialPosition.X;
		}
	}
}
