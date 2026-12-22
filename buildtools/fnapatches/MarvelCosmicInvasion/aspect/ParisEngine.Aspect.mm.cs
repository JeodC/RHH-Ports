using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod;
using Paris.Engine.Context;
using Paris.Engine.Cutscenes;
using Paris.Engine.Data;
using Paris.Engine.DialogSystem;
using Paris.Engine.Graphics;
using Paris.Engine.Localisation;
using Paris.Engine.Menu;
using Paris.Engine.Menu.Control;
using Paris.Engine.Scene;

// Aspect ratio support, adapted from orlax's marvel_invassion_4x3mod (MIT, see NOTICE.md)
// The game renders 480x270; keep the height and narrow the width to the display's aspect
namespace Paris.Engine
{
	public static class MCIAspect
	{
		public const float BaseWidth = 480f;
		public const float Height = 270f;
		public const float MinWidth = 310f;   // any narrower and the menus break apart

		public static readonly string[] ModeNames = new string[] { "AUTO", "16:9", "4:3", "SQUARE" };
		private static readonly float[] modeRatios = new float[] { 0f, 16f / 9f, 4f / 3f, MinWidth / Height };

		public static int Mode { get; private set; }

		private static readonly object refsLock = new object();   // menus load on worker threads too
		private static readonly List<WeakReference> contexts = new List<WeakReference>();

		private static int partyUpDrawnAt;
		private static int partyUpHiddenAt;

		private static string ConfigPath
		{
			get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mci_aspect.txt"); }
		}

		public static float Width
		{
			get { return EngineSettings.Singleton.GameResolution.X; }
		}

		public static bool Narrow
		{
			get { return Width < BaseWidth; }
		}

		// How far left the right edge moved
		public static float Delta
		{
			get { return BaseWidth - Width; }
		}

		public static float HalfDelta
		{
			get { return Delta * 0.5f; }
		}

		// The game's 9 px margin leaves the bottom-corner prompts too little room between them
		public static float CornerMargin
		{
			get { return (Width < 340f) ? 4f : 9f; }
		}

		public static void Init(GraphicsDevice device)
		{
			Mode = Load();
			Resize(device);
		}

		// Main menu only: a level's playfield sizes its targets once
		public static void SetMode(int mode)
		{
			Mode = mode;
			Save();
			Renderer renderer = Renderer.Singleton;
			float old = Width;
			Resize(renderer.GraphicsDevice);
			if (Width == old)
			{
				return;
			}
			renderer.SetBackBuffer();
			renderer.SetViewport();
			patch_ContextManager_Aspect.MCI_ResizeTargets();
			patch_Scene2d.MCI_ResizeTargets();
			patch_MenuContext.MCI_ResizeTargets();
			if (Scene2d.Active != null)
			{
				foreach (GameCamera2d camera in Scene2d.Active.GameCameras)
				{
					camera.SetScreenSize(EngineSettings.Singleton.GameResolution);
					camera.ForceReset = true;
				}
			}
			foreach (MenuContext context in Alive<MenuContext>(contexts))
			{
				((patch_MenuContext)context).MCI_PlaceButtons();
			}
			MCIMenuLayout.ApplyAll();
		}

		private static void Resize(GraphicsDevice device)
		{
			float ratio = (Mode == 0) ? DisplayRatio(device) : modeRatios[Mode];
			// Even widths keep centered art on whole pixels
			float width = MathHelper.Clamp(2f * (float)Math.Round(Height * 0.5f * ratio), MinWidth, BaseWidth);
			EngineSettings.Singleton.GameResolution = new Vector2(width, Height);
			Console.WriteLine("[MCI] Aspect " + ModeNames[Mode] + ": " + width + "x" + Height);
		}

		// The launcher passes PortMaster's DISPLAY_WIDTH and DISPLAY_HEIGHT as MCI_DISPLAY=WxH
		private static float DisplayRatio(GraphicsDevice device)
		{
			string[] size = (Environment.GetEnvironmentVariable("MCI_DISPLAY") ?? string.Empty).Split('x');
			int w;
			int h;
			if (size.Length == 2 && int.TryParse(size[0], out w) && int.TryParse(size[1], out h) && w > 0 && h > 0)
			{
				return (float)w / h;
			}
			return device.Adapter.CurrentDisplayMode.AspectRatio;
		}

		private static int Load()
		{
			return File.Exists(ConfigPath) ? Math.Max(0, Array.IndexOf(ModeNames, File.ReadAllText(ConfigPath).Trim())) : 0;
		}

		private static void Save()
		{
			try
			{
				File.WriteAllText(ConfigPath, ModeNames[Mode] + "\n");
			}
			catch (Exception e)
			{
				Console.WriteLine("[MCI] Aspect: can't write " + ConfigPath + ": " + e.Message);
			}
		}

		public static RenderTarget2D NewTarget()
		{
			return new RenderTarget2D(Renderer.Singleton.GraphicsDevice, (int)Width, (int)Height, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
		}

		public static void RenderShrunk(float shrink, Vector2 toward, SamplerState sampler, Action render)
		{
			Renderer r = Renderer.Singleton;
			Vector2 pos = r.CurrentPos;
			float scale = r.CurrentScale;
			Viewport viewport = r.CurrentViewport;
			bool depth = r.CurrentDepthEnabled;
			Effect effect = r.CurrentEffect;
			r.End();
			r.ForcedSamplerState = sampler;
			r.Begin(false, (toward * (1f - shrink) + pos) / shrink, viewport, scale * shrink, depth, effect);
			render();
			r.End();
			r.ForcedSamplerState = null;
			r.Begin(false, pos, viewport, scale, depth, effect);
		}

		public static float PartyUpRight { get; private set; }

		public static bool PartyUpShowing
		{
			get { return Recent(partyUpDrawnAt); }
		}

		public static bool PartyUpHidden
		{
			get { return Recent(partyUpHiddenAt); }
		}

		public static void PartyUpDrawn(float right)
		{
			PartyUpRight = right;
			partyUpDrawnAt = Environment.TickCount;
		}

		public static void HidePartyUp()
		{
			partyUpHiddenAt = Environment.TickCount;
		}

		private static bool Recent(int time)
		{
			return (uint)(Environment.TickCount - time) < 200;
		}

		public static void ContextReady(MenuContext context)
		{
			Track(contexts, context);
		}

		public static void Track(List<WeakReference> refs, object item)
		{
			lock (refsLock)
			{
				refs.RemoveAll(r => !r.IsAlive);
				if (!refs.Exists(r => r.Target == item))
				{
					refs.Add(new WeakReference(item));
				}
			}
		}

		public static List<T> Alive<T>(List<WeakReference> refs) where T : class
		{
			List<T> alive = new List<T>();
			lock (refsLock)
			{
				foreach (WeakReference r in refs)
				{
					T target = (T)r.Target;
					if (target != null)
					{
						alive.Add(target);
					}
				}
			}
			return alive;
		}
	}
}

namespace Paris.Engine.Graphics
{
	class patch_Renderer : Renderer
	{
		public patch_Renderer(Microsoft.Xna.Framework.Game game, WindowDisplayMode startDisplayMode) : base(game, startDisplayMode) { }

		// Init sizes the backbuffer and the render targets
		public extern void orig_Init();
		public override void Init()
		{
			MCIAspect.Init(this.GraphicsDevice);
			orig_Init();
		}
	}
}

namespace Paris.Engine.Context
{
	// patch_ContextManager already exists in ParisEngine.MCIPatches.mm.cs
	[MonoModPatch("Paris.Engine.Context.ContextManager")]
	class patch_ContextManager_Aspect : ContextManager
	{
		public patch_ContextManager_Aspect(Microsoft.Xna.Framework.Game game) : base(game) { }

		public static void MCI_ResizeTargets()
		{
			int w = (int)MCIAspect.Width;
			int h = (int)MCIAspect.Height;
			_postRenderTarget.Dispose();
			_postRenderTarget = MCIAspect.NewTarget();
			_displayRenderTarget.Dispose();
			_displayRenderTarget = MCIAspect.NewTarget();
			_contextRenderViewport = new Viewport(0, 0, w, h);
			_contextRenderProjection = Matrix.CreateOrthographicOffCenter(0f, w, h, 0f, 0f, 1f) * Matrix.CreateScale(1f, 1f, -1f);
		}
	}
}

namespace Paris.Engine.Scene
{
	class patch_GameCamera2d : GameCamera2d
	{
		public bool mci_inShot;
		public float mci_shotLean;   // how far BeatEmUpCamera moved a cutscene's shot
	}

	class patch_Scene2d : Scene2d
	{
		public static void MCI_ResizeTargets()
		{
			// Unset until the first scene loads
			if (_hudViews == null)
			{
				return;
			}
			for (int i = 0; i < _hudViews.Length; i++)
			{
				_hudViews[i].Dispose();
				_hudViews[i] = MCIAspect.NewTarget();
				_wipeTransitionViews[i].Dispose();
				_wipeTransitionViews[i] = MCIAspect.NewTarget();
			}
		}
	}
}

namespace Paris.Engine.Menu
{
	class patch_MenuContext : MenuContext
	{
		public patch_MenuContext(MenuButtons activeButtons, string menu) : base(activeButtons, menu) { }

		public extern void orig_Init();
		public override void Init()
		{
			orig_Init();
			MCIAspect.ContextReady(this);
			if (MCIAspect.Narrow)
			{
				this.MCI_PlaceButtons();
			}
		}

		public void MCI_PlaceButtons()
		{
			this._buttonDisplay.Origin = EngineSettings.Singleton.GameResolution + new Vector2(-MCIAspect.CornerMargin, -9f);
			this._buttonDisplay.RefreshLayout();
		}

		public static void MCI_ResizeTargets()
		{
			SecondaryTarget.Dispose();
			SecondaryTarget = new RenderTarget2D(Renderer.Singleton.GraphicsDevice, (int)MCIAspect.Width, (int)MCIAspect.Height);
		}
	}
}

namespace Paris.Engine.Menu.Control
{
	class patch_ButtonDisplay : ButtonDisplay
	{
		public patch_ButtonDisplay(Vector2 origin) : base(origin) { }

		public float MCI_LeftEdge()
		{
			return this._startPos.X;
		}

		// Shrink the bottom-right prompts toward their corner where they'd run into PARTY UP
		public extern void orig_Render();
		public new void Render()
		{
			float room = this.Origin.X - MCIAspect.PartyUpRight - 4f;
			if (!MCIAspect.Narrow || !MCIAspect.PartyUpShowing || this.IsVertical || room >= this._size.X)
			{
				orig_Render();
				return;
			}
			MCIAspect.RenderShrunk(Math.Max(0.75f, room / this._size.X), this.Origin, null, orig_Render);
		}
	}

	// "Hold to skip" draws at a fixed (452, 254), the bottom-right corner at 480
	class patch_HoldToSkipControl : HoldToSkipControl
	{
		public extern void orig_Render();
		public override void Render()
		{
			Vector2 offset = this.Offset;
			if (MCIAspect.Narrow)
			{
				// Subtitles take up that whole line in cutscenes
				bool subtitles = ContextManager.Singleton.CurrentContext is CutsceneContext;
				this.Offset = offset - new Vector2(MCIAspect.Delta, subtitles ? 40f : 0f);
			}
			orig_Render();
			this.Offset = offset;
		}
	}
}

namespace Paris.Engine.Cutscenes
{
	// Center the full-screen cinematics, made for 480
	class patch_Cutscene : Cutscene
	{
		// Not through RenderOffset, which belongs to ShakeCutsceneAction
		public extern void orig_Render(Vector3 parentPosition, float renderPriority);
		public new void Render(Vector3 parentPosition, float renderPriority)
		{
			if (MCIAspect.Narrow && (ContextManager.Singleton.CurrentContext is CutsceneContext
				|| this.CutscenePlayer == null || this.CutscenePlayer.Scene == null || this.CutscenePlayer.RenderedAsOverlay))
			{
				parentPosition.X -= MCIAspect.HalfDelta;
			}
			orig_Render(parentPosition, renderPriority);
		}
	}

	// Cutscenes place the camera by its left edge, for a 480 view; keep the shot's center
	abstract class patch_BasicGameObjectCutsceneCast : BasicGameObjectCutsceneCast
	{
		public extern Vector3 orig_get_Position();
		public extern void orig_set_Position(Vector3 value);
		public override Vector3 Position
		{
			get
			{
				return orig_get_Position();
			}
			set
			{
				orig_set_Position(value);
				patch_GameCamera2d camera = this._gameObject as patch_GameCamera2d;
				if (MCIAspect.Narrow && camera != null && this.CutscenePlayer != null && this.CutscenePlayer.Scene != null)
				{
					camera.mci_inShot = true;
					camera.Position = value + new Vector3(MCIAspect.HalfDelta + camera.mci_shotLean, 0f, 0f);
				}
			}
		}
	}

	// Subtitles show a line at a time and turn the page on a timer
	// Narrower lines would need more pages than the voice lasts, so text that wraps gets two lines
	class patch_DialogBubble : DialogBubble
	{
		private float mci_rise;   // from the usual line up to the first of two, or zero

		public extern void orig_ShowDialogBubble(string character, LocID dialogText, string soundName, float duration);
		public new void ShowDialogBubble(string character, LocID dialogText, string soundName, float duration)
		{
			this.MCI_SetRise(0f);
			orig_ShowDialogBubble(character, dialogText, soundName, duration);
			if (this.MCI_FitLines())
			{
				this._dialogBubbleText.Dlg.SetAutoAdvancePerBlock(duration);
				this.MCI_HoldLastPage(duration);
			}
		}

		public extern void orig_ShowDialogBubble(string soundName, string markerName);
		public new void ShowDialogBubble(string soundName, string markerName)
		{
			this.MCI_SetRise(0f);
			orig_ShowDialogBubble(soundName, markerName);
			this.MCI_FitLines();
		}

		// Stock keeps the portrait beside the line it draws last; put it beside the first of two
		public extern void orig_UpdateTextPosition(string speakerID);
		public new void UpdateTextPosition(string speakerID)
		{
			orig_UpdateTextPosition(speakerID);
			Vector3 pos = this._dialogBubblePortrait.Position;
			pos.Y = this._dialogBubblePortrait.InitialPosition.Y;
			if (this.mci_rise > 0f)
			{
				Dialog text = this._dialogBubbleText.Dlg;
				pos.Y -= this.mci_rise;
				int first = text._currentBlock * text.LinesPerBox;
				if (first < text.LineCount)
				{
					float width = Renderer.Singleton.MeasureString(text.TextFont.GetFontIndex(), text.Lines[first]).X;
					pos.X = (float)Math.Floor(text.Position.X + (text.BoxSize.X - width) * 0.5f - 22f);
				}
			}
			this._dialogBubblePortrait.Position = pos;
		}

		// Resetting the menu put its layout back, but not the spacing
		public extern void orig_Reset();
		public new void Reset()
		{
			this.mci_rise = 0f;
			this._dialogBubbleText.LineOffset = new Vector2(this._dialogBubbleText.LineOffset.X, 16f);
			orig_Reset();
		}

		// Set closer than the usual 16 and a little lower, two lines fit an intro's letterbox
		// and stay clear of the boss's health bar; button icons are too tall for that
		private bool MCI_FitLines()
		{
			Dialog text = this._dialogBubbleText.Dlg;
			bool wraps = MCIAspect.Narrow && text.LineCount > 1;
			this.MCI_SetRise(!wraps ? 0f : text.Lines.Exists(x => x.Contains("[")) ? 16f : 9f);
			return wraps;
		}

		private void MCI_SetRise(float rise)
		{
			if (rise == this.mci_rise)
			{
				return;
			}
			DialogControl text = this._dialogBubbleText;
			float spacing = (rise == 9f) ? 12f : 16f;
			text.LineOffset = new Vector2(text.LineOffset.X, spacing);
			text.BoxSize = new Vector2(text.BoxSize.X, (rise > 0f) ? 2f * spacing : spacing);
			((patch_MenuObject)(object)text).MCI_Place(text.Position + new Vector3(0f, this.mci_rise - rise, 0f));
			this.mci_rise = rise;
		}

		// Pages split the time by width, and a last page of a word or two is gone in a blink
		// The last page stays until the voice ends; turn to it sooner
		private void MCI_HoldLastPage(float duration)
		{
			const float hold = 1.5f;
			Dialog text = this._dialogBubbleText.Dlg;
			List<float> pages = text._autoAdvanceTimer;
			int last = (text.LineCount - 1) / text.LinesPerBox;
			if (last < 1)
			{
				return;
			}
			float left = duration;
			for (int i = 0; i < last; i++)
			{
				left -= pages[i];
			}
			float more = Math.Min(hold - left, pages[last - 1] - hold);
			if (more > 0f)
			{
				pages[last - 1] -= more;
				text._autoAdvanceDelay = pages[0];
			}
		}
	}

	// Subtitles inside a cutscene (Castle Doom's How to Play) ignore its position
	class patch_DialogCutsceneCast : DialogCutsceneCast
	{
		private Vector2 mci_designBox;   // zero until the first Play

		public extern void orig_Play(string text, float duration);
		public new void Play(string text, float duration)
		{
			if (this.mci_designBox == Vector2.Zero)
			{
				this.mci_designBox = this._dialog.BoxSize;
			}
			float fit = MCIAspect.Narrow ? Math.Min(this.mci_designBox.X, MCIAspect.Width - 20f) : this.mci_designBox.X;
			this._dialog.BoxSize = new Vector2(fit, this.mci_designBox.Y);
			orig_Play(text, duration);
		}

		public extern void orig_Render(Vector3 parentPosition, float renderPriority);
		public override void Render(Vector3 parentPosition, float renderPriority)
		{
			Vector2 pos = this._dialog.Position;
			if (MCIAspect.Narrow)
			{
				float fit = this._dialog.BoxSize.X;
				float x = pos.X - MCIAspect.HalfDelta + (this.mci_designBox.X - fit) * 0.5f;
				this._dialog.Position = new Vector2((float)Math.Round(MathHelper.Clamp(x, 10f, MCIAspect.Width - 10f - fit)), pos.Y);
			}
			orig_Render(parentPosition, renderPriority);
			this._dialog.Position = pos;
		}
	}
}
