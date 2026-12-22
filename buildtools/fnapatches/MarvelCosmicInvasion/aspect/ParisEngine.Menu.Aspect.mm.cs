using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Paris.Engine.Graphics;
using Paris.Engine.Graphics.Animations;
using Paris.Engine.Helper;
using Paris.Engine.Menu;
using Paris.Engine.Menu.Control;
using Paris.Engine.Player;

// Fit the menus, laid out for 480, into the narrower view
// Each pass starts over from the 480 layout
namespace Paris.Engine
{
	public static class MCIMenuLayout
	{
		private sealed class Original
		{
			public Vector3 Position;
			public Vector2 TextBox;    // DialogControl
			public Rectangle Frame;    // NinePatchControl and ColoredBoxControl
			public float Scale;        // AnimatedObjectControl
		}

		private enum Anchor { Keep, Center, Right }

		private sealed class Profile
		{
			public readonly Dictionary<string, Anchor> Fixed = new Dictionary<string, Anchor>();
			public Action<GameMenu> Finish;
			public bool FitDialogs = true;

			public Profile()
			{
				// The countdown bars are placed at x 0, and drawn in the middle of 480
				this.Fix(Anchor.Center, "TimerBase", "TimerBG");
			}

			public void Fix(Anchor anchor, params string[] names)
			{
				foreach (string name in names)
				{
					this.Fixed[name] = anchor;
				}
			}
		}

		private static readonly ConditionalWeakTable<MenuObject, Original> originals = new ConditionalWeakTable<MenuObject, Original>();
		private static readonly List<WeakReference> menus = new List<WeakReference>();

		public static float LeftMargin
		{
			get { return (MCIAspect.Width <= 320f) ? 35f : 20f; }
		}

		public static float HeroPanelSpacing { get; private set; }

		// A sub-menu that fits any screen as one block moves with its parent
		// A wider one (the subtitles, the event banner) gets a layout, and its control stays put
		public static void MenuReady(GameMenu menu)
		{
			patch_GameMenu state = (patch_GameMenu)menu;
			if (state.mci_subMenu)
			{
				if (FitsAsUnit(menu))
				{
					return;
				}
				state.mci_ownLayout = true;
			}
			MCIAspect.Track(menus, menu);
			if (MCIAspect.Narrow)
			{
				Apply(menu);
			}
		}

		public static void ApplyAll()
		{
			foreach (GameMenu menu in MCIAspect.Alive<GameMenu>(menus))
			{
				Apply(menu);
			}
		}

		private static void Apply(GameMenu menu)
		{
			try
			{
				foreach (MenuObject root in menu.ObjectList)
				{
					Restore(root, Vector3.Zero);
				}
				if (MCIAspect.Narrow)
				{
					Adapt(menu);
					foreach (MenuObject root in menu.ObjectList)
					{
						PinSubMenus(root);
					}
				}
			}
			catch (Exception e)
			{
				Console.WriteLine("[MCI] Aspect: menu layout failed: " + e);
			}
		}

		private static void Adapt(GameMenu menu)
		{
			// Castle Doom's progression is one 467 px composition; leave it whole, cut off on the right
			if (Has(menu, "PalettesDisplayZone"))
			{
				return;
			}
			foreach (MenuObject root in menu.ObjectList)
			{
				FitFullScreenBoxes(root);
			}
			Profile profile = new Profile();
			if (Has(menu, "PlayerPanels"))
			{
				AdaptMainHud(menu);
			}
			else if (Has(menu, "CharacterSelectionZone"))
			{
				AdaptCharacterSelect(menu);
			}
			else
			{
				Detect(menu, profile);
				foreach (MenuObject root in menu.ObjectList)
				{
					AdaptNode(root, profile);
				}
				if (profile.Finish != null)
				{
					profile.Finish(menu);
				}
			}
			if (profile.FitDialogs)
			{
				foreach (MenuObject root in menu.ObjectList)
				{
					FitDialogs(root);
				}
			}
		}

		private static void Detect(GameMenu menu, Profile p)
		{
			if (Has(menu, "MainMenuGroup"))
			{
				p.Fix(Anchor.Keep, "MainBG", "DoomGroup", "RightPanel", "OptionsSelection");
				p.Finish = AdaptMainMenu;
			}
			else if (Has(menu, "Stages"))
			{
				// Mission Select scrolls its map, and puts the cursor on it, from the real width
				p.Fix(Anchor.Keep, "Stages", "Cursor", "RenderLines");
			}
			else if (Has(menu, "Warning"))
			{
				// Popups center their window from the real width and place the rest relative to it
				p.Fix(Anchor.Keep, "Warning", "Info", "DialogControl", "SelectionMenuControl");
				p.Fix(Anchor.Center, "TitleText");
				p.FitDialogs = false;
			}
			else if (Has(menu, "MoveListSelection"))
			{
				// The tabs already spread over the real width; only R sits on the right
				p.Fix(Anchor.Keep, "MoveListSelection");
				p.Finish = m => Shift(Find(m, "ButtonControl1"), -MCIAspect.Delta);
			}
			else if (Has(menu, "HeroLabGroup"))
			{
				p.Fix(Anchor.Keep, "Arrows", "CharacterSelectCarousel");
				p.Fix(Anchor.Center, "Header");
				p.Fix(Anchor.Right, "TeamFrame");
				p.Finish = AdaptHeroLab;
			}
			else if (Has(menu, "EquipmentGroup"))
			{
				// Reed's Lab fits once its item rows and details are centered together
				p.Fix(Anchor.Keep, "MovingStabilizers");
				p.Fix(Anchor.Center, "EquipmentGroup", "EventsGroup", "ModifiersGroup", "Cursor");
				p.FitDialogs = false;
			}
			else if (Has(menu, "Element4"))
			{
				// FilterAgency stacks the cards
				p.Fix(Anchor.Keep, "Icon", "Title");
			}
			else if (Has(menu, "StabilizerTally"))
			{
				// The results panel is centered as a whole; the game moves its outer groups from x 0
				p.Fix(Anchor.Center, "StabilizerTally", "PaletteToSabilizerIcons", "DamageDealt", "DamageReceived", "BatteriesCollected");
				p.Finish = AdaptAwards;
				p.FitDialogs = false;
			}
			else if (Has(menu, "CreditGroup"))
			{
				// The credits fill their group from the real width
				p.Fix(Anchor.Keep, "CreditGroup");
				p.Fix(Anchor.Center, "Asteroids");
			}
			else if (Has(menu, "CubesGroup"))
			{
				p.Fix(Anchor.Keep, "CubesGroup");
				p.Finish = AdaptCosmicMatrix;
			}
			else if (Has(menu, "CorpsFilesControl"))
			{
				p.Fix(Anchor.Right, "InfoPanelBackground");
				p.Finish = AdaptCorpsFiles;
			}
			else if (Has(menu, "AchievementsListControl"))
			{
				p.Finish = AdaptAchievements;
			}
			else if (Has(menu, "Dash"))
			{
				// The LAN panel slides in from the left, PARTY UP sits in the bottom-left corner
				p.Fix(Anchor.Keep, "Dash", "OnlineState");
				p.Finish = m => ShiftTo(Find(m, "OnlineState"), MCIAspect.CornerMargin);
			}
			else if (Has(menu, "DestinationAnchors"))
			{
				// Castle Doom equipment flies to its player's panel
				p.Fix(Anchor.Keep, "DestinationAnchors");
				p.Finish = AdaptEquipment;
			}
			else if (Has(menu, "Debuffs"))
			{
				p.Fix(Anchor.Keep, "Buffs");
				p.Fix(Anchor.Right, "Debuffs");
			}
			else if (Has(menu, "TypeIconEnd"))
			{
				// The event's result comes in a banner from x 0 to 384, with the icon on its right end
				p.Fix(Anchor.Center, "TypeIconEnd");
				p.Finish = AdaptEventResult;
			}
			else if (Has(menu, "DialogBubbleText"))
			{
				p.Finish = AdaptSubtitles;
			}
		}

		private static void AdaptMainHud(GameMenu menu)
		{
			PlacePlayers(Find(menu, "PlayerPanels"));
			foreach (string name in new string[] { "GoArrow", "SiegeGageGroup", "CosmicCubeSocket" })
			{
				Shift(Find(menu, name), -MCIAspect.Delta);
			}
			foreach (string name in new string[] { "BossHUD1", "TimerGroup", "PauseBanner", "EnemiesDefeated", "TotalTime", "GameOverSelection", "ContinueSelection" })
			{
				Shift(Find(menu, name), -MCIAspect.HalfDelta);
			}

			// The overviews take the pause list's place on demand (MainHUD.StatePaused)
			CenterFrom(menu, "PauseSelection", 116f);
			CenterFrom(menu, "ChallengesOverview", 349f);
			CenterFrom(menu, "ArcadeModifiersOverview", 373.5f);
			CenterFrom(menu, "CastleDoomGameOverview", 373.5f);
			ShiftTo(Find(menu, "OptionsSelection"), LeftMargin);
			ShiftTo(Find(menu, "OptionsArrowUp"), MCIAspect.Width * 0.5f);

			for (int i = 0; i < 4; i++)
			{
				// Perks leave room at the top for P3 and P4's bars
				ShrinkForPlayers(Find(menu, "PerkSelectPanel" + i), 0.87f, new Vector2(0f, 245f));
				ShrinkForPlayers(Find(menu, "EndResultPanel" + i), 1f, new Vector2(MCIAspect.Width * 0.5f, 84f));
			}
		}

		private static void ShrinkForPlayers(MenuObject panel, float most, Vector2 toward)
		{
			patch_SubMenuControl sub = (patch_SubMenuControl)panel;
			sub.mci_shrinkMost = most;
			sub.mci_shrinkToward = toward;
		}

		// P1 and P2 side by side, P3 and P4 below them; the game spaces the four 120 px apart
		private static void PlacePlayers(MenuObject row)
		{
			float column = MCIAspect.Width * 0.5f + 2f;
			for (int i = 0; i < row.Children.Count; i++)
			{
				Shift((MenuObject)row.Children[i], (i % 2) * column - i * 120f, (i / 2) * 34f);
			}
		}

		private static void AdaptCharacterSelect(GameMenu menu)
		{
			Shift(Find(menu, "MainBG"), -MCIAspect.HalfDelta);

			// The game centers the roster in this zone
			MenuObject zone = Find(menu, "CharacterSelectionZone");
			if (zone.Children.Count == 0)
			{
				Place(zone, new Vector3(0f, zone.Position.Y, zone.Position.Z));
			}

			// Each panel draws its bar from 23 to 97, and from 11 while its player picks, with a level
			// badge in front; at 310 that leaves 3 px on either side
			float grow = (MCIAspect.Width - MCIAspect.MinWidth) / (MCIAspect.BaseWidth - MCIAspect.MinWidth);
			float first = -8f + 8f * grow;
			float last = 210f + 150f * grow;
			HeroPanelSpacing = (last - first) / 3f;
			for (int i = 0; i < 4; i++)
			{
				ShiftTo(Find(menu, "Panel" + i), (float)Math.Round(first + HeroPanelSpacing * i));
			}
			// The hero art still overlaps; draw right to left to keep each left neighbor on top
			int start = menu.ObjectList.IndexOf(Find(menu, "Panel0"));
			if (menu.ObjectList[start + 1].Name == "Panel1")
			{
				menu.ObjectList.Reverse(start, 4);
			}

			foreach (string name in new string[] { "EveryoneReady", "UnlockPopup" })
			{
				MenuObject mo = Find(menu, name);
				ClampWide(mo);
				Shift(mo, -MCIAspect.HalfDelta);
			}
			// At 480 it fits between the players' bubbles; put it above them
			Shift(Find(menu, "EveryoneReady"), 0f, -17f);

			// Arcade's settings prompt would land under CONFIRM; the top left corner is free
			MenuObject prompt = Find(menu, "ButtonShowOptions");
			Shift(prompt, 32f - prompt.Position.X, 17f - prompt.Position.Y);
			AdaptSlidingPanel((MenuObject)Find(menu, "CustomArcadeSettings").GetChildObject("BG"), "TooltipNinePatch");
		}

		private static void AdaptMainMenu(GameMenu menu)
		{
			float halfDelta = MCIAspect.HalfDelta;
			// The art darkens from x 404, where the menu covers it at 480
			Shift(Find(menu, "MainBG"), -MathHelper.Clamp(404f - MCIAspect.Width, 0f, halfDelta));
			// Doom stands on the left of the castle; move both, only as far as keeps him on screen
			foreach (MenuObject layer in Find(menu, "DoomGroup").Children)
			{
				Shift(layer, -Math.Min(halfDelta, 24f));
			}
			AdaptSlidingPanel(Find(menu, "RightPanel"), "RightPanelDescriptionBG");
			ShiftTo(Find(menu, "OptionsSelection"), LeftMargin);
		}

		// The game slides these panels in to x 0; draw their art shifted and move their contents
		// Only the description bar spans the screen
		private static void AdaptSlidingPanel(MenuObject panel, string bar)
		{
			Art(panel).mci_artShift = -MCIAspect.Delta;
			foreach (MenuObject child in panel.Children)
			{
				if (child.Name == bar)
				{
					AdaptNode(child, new Profile());
				}
				else
				{
					Shift(child, -MCIAspect.Delta);
				}
			}
		}

		private static void AdaptHeroLab(GameMenu menu)
		{
			MenuObject title = Find(menu, "Title");
			ShiftTo(title, Math.Max(8f, title.Position.X));
			Shift(Find(menu, "TeamTrackButton"), -MCIAspect.HalfDelta);

			// HeroLab.Init makes every hero at the first one's position, right of the hero list
			MenuObject hero = (MenuObject)Find(menu, "Heroes").Children[0];
			ShiftTo(hero, Math.Max(Find(menu, "CharacterSelectCarousel").Position.X + 82f, hero.Position.X));

			// L goes back on screen with the palette pips, and R stays at the name bar's right end
			MenuObject left = Find(menu, "PaletteLeftButton");
			float d = Math.Max(0f, 2f - left.Position.X);
			Shift(Find(menu, "PaletteGroup"), d);
			Shift(Find(menu, "PaletteRightButton"), -d);

			// The banner and the team level overlap; draw the team level on top
			MenuObject header = Find(menu, "Header");
			MenuObject team = Find(menu, "TeamFrame");
			List<GameObject2d> siblings = header.Parent.Children;
			siblings.Remove(team);
			siblings.Insert(siblings.IndexOf(header) + 1, team);
		}

		// Castle Doom's three award badges are drawn as one, 384 px wide
		private static void AdaptAwards(GameMenu menu)
		{
			FitDialogs(Find(menu, "TutorialMessage"));
			const float middle = 180f;
			float center = MCIAspect.Width * 0.5f;
			float shrink = MCIAspect.Width / 392f;
			if (shrink >= 1f)
			{
				return;
			}
			foreach (string name in new string[] { "BadgeBase", "Insignia" })
			{
				AnimatedObjectControl art = (AnimatedObjectControl)Find(menu, name);
				art.Scale = shrink;
				Place(art, new Vector3((float)Math.Round(center - MCIAspect.BaseWidth * 0.5f * shrink), (float)Math.Round(middle * (1f - shrink)), art.Position.Z));
			}
			foreach (string name in new string[] { "DamageDealt", "DamageReceived", "BatteriesCollected" })
			{
				MenuObject award = Find(menu, name);
				float dx = (float)Math.Round((award.GetChildObject("LocalPlayerIconAnchor").Position.X - center) * (shrink - 1f));
				foreach (MenuObject child in award.Children)
				{
					// The titles stay up, clear of the player's name
					Shift(child, dx, (child is DialogControl) ? 0f : (float)Math.Round((child.Position.Y - middle) * (shrink - 1f)));
				}
			}
		}

		private static void AdaptCosmicMatrix(GameMenu menu)
		{
			// The cubes sit on hex slots in the background's art, so the grid moves with it
			// It goes down to the banners, and the item info up to meet it, drawn over the cubes
			const float lower = 30f;
			const float raise = 10f;
			MenuObject info = Find(menu, "VaultItemInfo");
			MenuObject cubes = Find(menu, "CubesGroup");
			MenuObject bg = info.Parent;
			if (cubes.Parent != bg)
			{
				menu.ObjectList.Remove(cubes);
				cubes.SetParent(bg, bg.Children.IndexOf(info));
			}
			Place(bg, bg.Position + new Vector3(0f, lower, 0f));
			Art(bg).mci_artLowered = lower;
			Shift(Find(menu, "CubeSelectionMenu"), 0f, lower);
			foreach (string name in new string[] { "VaultItemInfo", "LockedVaultItemInfo", "StartItemInfo" })
			{
				Shift(Find(menu, name), 0f, -raise);
			}
			MenuObject counts = Find(menu, "Collection");
			Shift(counts, MCIAspect.Width - 8f - counts.GetSelectionZone().Right);
		}

		private static void AdaptCorpsFiles(GameMenu menu)
		{
			const float listRight = 171f;    // the selected file's bar
			const float heroWidth = 90f;
			Rectangle frame = Find(menu, "InfoPanelForeground").GetSelectionZone();
			Shift(Find(menu, "InfoPanelBackground"), MCIAspect.Width - frame.Right);
			// The bars' left ends are plain slants, so up to 12 px of them can go
			float overlap = MathHelper.Clamp(listRight - (MCIAspect.Width - frame.Width), 0f, 12f);
			foreach (string name in new string[] { "CorpsFilesControl", "ArrowTop", "ArrowBottom" })
			{
				Shift(Find(menu, name), -overlap);
			}

			// The hero stands between the list and the info lines, if it fits; its bio stays put
			MenuObject hero = Find(menu, "CharacterAnimation");
			float right = Find(menu, "InfoGroup").Position.X;
			Art(hero).mci_artHidden = right - listRight < heroWidth;
			Place(hero, new Vector3((float)Math.Round((listRight + right) * 0.5f), hero.Position.Y, hero.Position.Z));
		}

		// Rows draw from 64 px left of the list, selection arrow included, to 240 px right of it
		private static void AdaptAchievements(GameMenu menu)
		{
			ShiftTo(Find(menu, "AchievementsListControl"), (MCIAspect.Width - 304f) * 0.5f + 64f);
		}

		private static void AdaptEquipment(GameMenu menu)
		{
			PlacePlayers(Find(menu, "DestinationAnchors"));

			// The panel is 329 wide; take what doesn't fit out of its plain middle
			// The bottom border's name does end in a space
			int cut = Math.Max(0, 333 - (int)MCIAspect.Width);
			foreach (string name in new string[] { "BorderBaseTop", "BorderBaseBottom " })
			{
				Art(Find(menu, name)).mci_artCut = cut;
			}
			Shift(Find(menu, "Icon"), cut / 2);
			Shift(Find(menu, "ChargeIndicator"), -cut / 2);
		}

		// Centers the text on what's in view of the banner
		private static void AdaptEventResult(GameMenu menu)
		{
			foreach (string name in new string[] { "Success", "RewardDescription" })
			{
				ShiftTo(Find(menu, name), (float)Math.Round((384f - MCIAspect.HalfDelta) * 0.5f));
			}
		}

		// The speaker's portrait is drawn 22 px left of the text
		private static void AdaptSubtitles(GameMenu menu)
		{
			const float left = 26f;
			DialogControl text = (DialogControl)Find(menu, "DialogBubbleText");
			text.BoxSize = new Vector2(MCIAspect.Width - left - 10f, text.BoxSize.Y);
			Place(text, new Vector3(left, text.Position.Y, text.Position.Z));
		}

		private static void AdaptNode(MenuObject obj, Profile profile)
		{
			float width = MCIAspect.Width;
			float delta = MCIAspect.Delta;
			float halfDelta = MCIAspect.HalfDelta;
			Original o = Get(obj);
			string name = obj.Name ?? string.Empty;
			float x = o.Position.X;

			Anchor anchor;
			if (profile.Fixed.TryGetValue(name, out anchor))
			{
				Shift(obj, (anchor == Anchor.Right) ? -delta : ((anchor == Anchor.Center) ? -halfDelta : 0f));
				return;
			}
			if (IsFullScreenBox(obj, o))
			{
				return;
			}

			// Children hold screen coordinates, so a group itself stays put
			if (obj is GroupControl && obj.Children.Count > 0)
			{
				foreach (MenuObject child in obj.Children)
				{
					AdaptNode(child, profile);
				}
				return;
			}

			// Full-screen art and the layers on it get cropped on both sides; the rest on it adapts
			bool art = IsArt(obj);
			if (art && IsBackground(name))
			{
				Place(obj, new Vector3(x - halfDelta, o.Position.Y, o.Position.Z));
				foreach (MenuObject child in obj.Children)
				{
					if (IsArt(child) && child.Children.Count == 0)
					{
						Shift(child, -halfDelta);
					}
					else
					{
						AdaptNode(child, profile);
					}
				}
				return;
			}

			// Banners drawn from x 0 carry their offset in the sprite, so go by where their contents sit
			if (art && Math.Abs(x) < 1f)
			{
				float lo = float.MaxValue;
				float hi = float.MinValue;
				ContentExtent(obj, ref lo, ref hi);
				if (lo <= hi)
				{
					float mid = (lo + hi) * 0.5f;
					Shift(obj, (mid < 160f) ? 0f : ((mid > 320f) ? -delta : -halfDelta));
					return;
				}
			}

			// Description boxes and their frames stretch to the new width
			DialogControl dialog = obj as DialogControl;
			if (dialog != null && x <= 60f && o.TextBox.X >= 300f)
			{
				dialog.BoxSize = new Vector2(width - 24f, o.TextBox.Y);
				ShiftTo(obj, 12f);
				return;
			}
			NinePatchControl frame = obj as NinePatchControl;
			if (frame != null && x <= 40f && o.Frame.Width >= 300)
			{
				frame.Size = new Rectangle(o.Frame.X, o.Frame.Y, (int)width - 16, o.Frame.Height);
				ShiftTo(obj, 8f);
				return;
			}
			ClampWide(obj);

			// Everything else keeps to the side it was on
			Rectangle zone = SelectionZone(obj);
			float dx = -halfDelta;
			if (x >= 330f)
			{
				dx = -delta;
			}
			else if (x <= 115f && zone.Right <= 280)
			{
				dx = (x <= 12f) ? 0f : (float)Math.Round(x * width / MCIAspect.BaseWidth) - x;
			}
			if (x >= 0f && x + dx < 4f && zone.Width < 300)
			{
				dx = 4f - x;
			}
			Shift(obj, dx);
		}

		private static void FitFullScreenBoxes(MenuObject obj)
		{
			Original o = Get(obj);
			if (IsFullScreenBox(obj, o))
			{
				((ColoredBoxControl)obj).Dimensions = new Rectangle(o.Frame.X, o.Frame.Y, (int)MCIAspect.Width, o.Frame.Height);
			}
			foreach (MenuObject child in obj.Children)
			{
				FitFullScreenBoxes(child);
			}
		}

		private static void ClampWide(MenuObject obj)
		{
			Original o = Get(obj);
			DialogControl dialog = obj as DialogControl;
			if (dialog != null)
			{
				dialog.BoxSize = new Vector2(Math.Min(o.TextBox.X, MCIAspect.Width - 20f), o.TextBox.Y);
			}
			NinePatchControl frame = obj as NinePatchControl;
			int over = o.Frame.Width - ((int)MCIAspect.Width - 8);
			if (frame != null && over > 0)
			{
				frame.Size = new Rectangle(o.Frame.X + over / 2, o.Frame.Y, o.Frame.Width - over, o.Frame.Height);
			}
			foreach (MenuObject child in obj.Children)
			{
				ClampWide(child);
			}
		}

		// Text boxes keep their 480 width wherever their parent moved them
		// Fit any that crosses an edge, around its center; the text wraps again
		private static void FitDialogs(MenuObject obj)
		{
			const float margin = 10f;
			float right = MCIAspect.Width - margin;
			DialogControl dialog = obj as DialogControl;
			if (dialog != null && (dialog.Position.X < margin || dialog.Position.X + dialog.BoxSize.X > right))
			{
				Vector2 box = dialog.BoxSize;
				float fit = Math.Min(box.X, right - margin);
				float x = MathHelper.Clamp(dialog.Position.X + (box.X - fit) * 0.5f, margin, right - fit);
				dialog.BoxSize = new Vector2(fit, box.Y);
				Place(dialog, new Vector3((float)Math.Round(x), dialog.Position.Y, dialog.Position.Z));
			}
			foreach (MenuObject child in obj.Children)
			{
				FitDialogs(child);
			}
		}

		private static bool FitsAsUnit(GameMenu menu)
		{
			// Castle Doom's buffs and debuffs each start beside a gauge, in opposite corners
			if (Has(menu, "Debuffs"))
			{
				return false;
			}
			float lo = float.MaxValue;
			float hi = float.MinValue;
			foreach (MenuObject root in menu.ObjectList)
			{
				Original o = Get(root);
				if (Math.Abs(o.Position.X) >= 1f)
				{
					lo = Math.Min(lo, o.Position.X);
					hi = Math.Max(hi, o.Position.X + o.Frame.Width);
				}
				ContentExtent(root, ref lo, ref hi);
			}
			return hi - lo <= MCIAspect.MinWidth - 20f;
		}

		// Horizontal span of what's placed inside an object, leaving out layers drawn from x 0
		private static void ContentExtent(MenuObject obj, ref float lo, ref float hi)
		{
			foreach (MenuObject child in obj.Children)
			{
				Original o = Get(child);
				if (Math.Abs(o.Position.X) >= 1f)
				{
					lo = Math.Min(lo, o.Position.X);
					hi = Math.Max(hi, o.Position.X + o.TextBox.X);
				}
				ContentExtent(child, ref lo, ref hi);
			}
		}

		// A sub-menu with a layout stays where the game put it, wherever its parent went
		private static void PinSubMenus(MenuObject obj)
		{
			SubMenuControl sub = obj as SubMenuControl;
			if (sub != null && sub.Menu != null && ((patch_GameMenu)sub.Menu).mci_ownLayout)
			{
				Place(sub, Get(sub).Position);
			}
			foreach (MenuObject child in obj.Children)
			{
				PinSubMenus(child);
			}
		}

		private static Original Get(MenuObject obj)
		{
			return originals.GetValue(obj, Capture);
		}

		private static Original Capture(MenuObject obj)
		{
			Original o = new Original();
			o.Position = obj.InitialPosition;
			DialogControl dialog = obj as DialogControl;
			NinePatchControl frame = obj as NinePatchControl;
			ColoredBoxControl box = obj as ColoredBoxControl;
			AnimatedObjectControl art = obj as AnimatedObjectControl;
			if (dialog != null)
			{
				o.TextBox = dialog.BoxSize;
			}
			else if (frame != null)
			{
				o.Frame = frame.Size;
			}
			else if (box != null)
			{
				o.Frame = box.Dimensions;
			}
			else if (art != null)
			{
				o.Scale = art.Scale;
			}
			return o;
		}

		// What the game adds after Init (hero art in the character select panels) is placed from
		// moved positions, so its parent's move comes off
		private static void Restore(MenuObject obj, Vector3 parentShift)
		{
			// CharacterSelectionContainer fills the roster once, for the width it had
			if (obj.Name == "CharacterSelectionZone" && obj.Children.Count > 0)
			{
				return;
			}
			Original o;
			if (!originals.TryGetValue(obj, out o))
			{
				o = Capture(obj);
				o.Position -= parentShift;
				originals.Add(obj, o);
			}
			Vector3 shift = obj.InitialPosition - o.Position;
			foreach (MenuObject child in obj.Children)
			{
				Restore(child, shift);
			}

			DialogControl dialog = obj as DialogControl;
			NinePatchControl frame = obj as NinePatchControl;
			ColoredBoxControl box = obj as ColoredBoxControl;
			patch_AnimatedObjectControl art = obj as patch_AnimatedObjectControl;
			if (dialog != null)
			{
				dialog.BoxSize = o.TextBox;
			}
			else if (frame != null)
			{
				frame.Size = o.Frame;
			}
			else if (box != null)
			{
				box.Dimensions = o.Frame;
			}
			else if (art != null)
			{
				art.Scale = o.Scale;
				art.mci_artShift = 0f;
				art.mci_artLowered = 0f;
				art.mci_artCut = 0;
				art.mci_artHidden = false;
			}
			Place(obj, o.Position);
		}

		private static bool IsFullScreenBox(MenuObject obj, Original o)
		{
			return obj is ColoredBoxControl && o.Frame.Width >= 400;
		}

		private static bool IsArt(MenuObject obj)
		{
			return obj is AnimatedObjectControl || obj is MenuTextureControl;
		}

		private static bool IsBackground(string name)
		{
			return name == "TitleScreen" || name == "BGFadeIn"
				|| name.Equals("BG", StringComparison.OrdinalIgnoreCase)
				|| name.EndsWith("Background");
		}

		// Measuring text before Paris.StartInit loads the fonts caches font 0 into the FontID, which
		// the default menu style shares; every menu would draw in the wrong font
		private static Rectangle SelectionZone(MenuObject obj)
		{
			return (Renderer.Singleton.FontManager.FontCount == 0) ? Rectangle.Empty : obj.GetSelectionZone();
		}

		private static bool Has(GameMenu menu, string name)
		{
			return Find(menu, name) != null;
		}

		private static MenuObject Find(GameMenu menu, string name)
		{
			return menu.GetMenuObjectByName(name);
		}

		private static patch_AnimatedObjectControl Art(MenuObject obj)
		{
			return (patch_AnimatedObjectControl)obj;
		}

		// Children don't follow a parent that isn't initialized
		public static void MoveTree(MenuObject obj, Vector3 delta)
		{
			Place(obj, obj.Position + delta);
			foreach (MenuObject child in obj.Children)
			{
				MoveTree(child, delta);
			}
		}

		// Moves what the game centers on x at 480 to the middle of the view
		private static void CenterFrom(GameMenu menu, string name, float x)
		{
			MenuObject obj = Find(menu, name);
			ShiftTo(obj, (float)Math.Round(obj.Position.X + MCIAspect.Width * 0.5f - x));
		}

		private static void ShiftTo(MenuObject obj, float x)
		{
			Shift(obj, x - obj.Position.X);
		}

		// Carries the children along
		private static void Shift(MenuObject obj, float dx, float dy = 0f)
		{
			Vector3 d = new Vector3(dx, dy, 0f);
			obj.InitialPosition += d;
			obj.Position += d;
		}

		// Leaves the children where they are
		private static void Place(MenuObject obj, Vector3 pos)
		{
			((patch_MenuObject)obj).MCI_Place(pos);
		}
	}
}

namespace Paris.Engine.Menu
{
	class patch_GameMenu : GameMenu
	{
		public bool mci_subMenu;
		public bool mci_ownLayout;

		public extern void orig_Init();
		public override void Init()
		{
			orig_Init();
			MCIMenuLayout.MenuReady(this);
		}

		public extern void orig_Reset();
		public new void Reset()
		{
			orig_Reset();
			MCIMenuLayout.MenuReady(this);
		}
	}

	class patch_MenuObject : MenuObject
	{
		private bool _ignoreChildPositioning;

		public void MCI_Place(Vector3 pos)
		{
			this._ignoreChildPositioning = true;
			this.Position = pos;
			this.InitialPosition = pos;
			this._ignoreChildPositioning = false;
		}
	}
}

namespace Paris.Engine.Menu.Control
{
	class patch_SubMenuControl : SubMenuControl
	{
		private GameMenu _menu;
		public float mci_shrinkMost;
		public Vector2 mci_shrinkToward;

		public extern void orig_Init();
		public override void Init()
		{
			if (this._menu != null)
			{
				((patch_GameMenu)this._menu).mci_subMenu = true;
			}
			orig_Init();
		}

		// The perk and level result panels sit 120 px apart, one per player
		public extern void orig_Render();
		public override void Render()
		{
			int players = (MCIAspect.Narrow && this.mci_shrinkMost != 0f) ? PlayerManager.Singleton.Players.Count : 0;
			if (players < 3)
			{
				orig_Render();
				return;
			}
			float shrink = Math.Min(this.mci_shrinkMost, MCIAspect.Width / (120f * players));
			MCIAspect.RenderShrunk(shrink, this.mci_shrinkToward, SamplerState.LinearClamp, orig_Render);
		}
	}

	class patch_AnimatedObjectControl : AnimatedObjectControl
	{
		// These move, narrow or hide the art alone, not its children
		public float mci_artShift;
		public float mci_artLowered;
		public int mci_artCut;
		public bool mci_artHidden;

		public extern void orig_RenderAnimatedObject(Vector2 pos);
		public override void RenderAnimatedObject(Vector2 pos)
		{
			if (this.mci_artHidden)
			{
				return;
			}
			if (this.mci_artCut > 0)
			{
				this.MCI_RenderCut(pos);
				return;
			}
			pos.X += this.mci_artShift;
			if (this.mci_artLowered > 0f)
			{
				// Fill the rows uncovered at the top
				orig_RenderAnimatedObject(pos - new Vector2(0f, this.mci_artLowered));
			}
			orig_RenderAnimatedObject(pos);
		}

		// Both ends of the art, moved in over the columns cut from its middle
		private void MCI_RenderCut(Vector2 pos)
		{
			Animator2dData.Frame frame = this.Animator.CurrentFrame;
			Vector2 source = frame.Rect.Origin2D();
			Vector2 size = this.Animator.GetCurrentFrameRect(false).Size();
			float left = (float)Math.Floor((size.X - this.mci_artCut) * 0.5f);
			float right = size.X - this.mci_artCut - left;
			pos += frame.Pos + new Vector2(this.mci_artCut / 2, 0f);
			this.MCI_RenderPart(source, new Vector2(left, size.Y), pos);
			this.MCI_RenderPart(source + new Vector2(size.X - right, 0f), new Vector2(right, size.Y), pos + new Vector2(left, 0f));
		}

		private void MCI_RenderPart(Vector2 source, Vector2 size, Vector2 pos)
		{
			Renderer.Singleton.DrawTexture(this.Animator.AnimationData.Textures[0], source, size, pos, size, this.Animator.AnimColor, this.GetRenderPriority());
		}
	}
}
