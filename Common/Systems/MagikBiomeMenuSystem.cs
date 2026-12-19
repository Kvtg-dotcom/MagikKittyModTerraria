using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Projectiles;
using Terraria.Localization;

namespace MagikKittyMod.Common.Systems
{
	// Menu en pantalla para elegir bioma al entrar en el portal del Inframundo.
	// Se abre solo cuando MagikKittyPlayer.magikBiomeMenuOpen es true (lo activa
	// MagikHellPortal) y se cierra solo cuando vuelve a ser false: al elegir un
	// bioma o al alejarte del portal. Las teclas de bioma de siempre siguen
	// funcionando como atajos (las gestiona MagikKittyPlayer.ProcessTriggers).
	public class MagikBiomeMenuSystem : ModSystem
	{
		private UserInterface menuInterface;
		private MagikBiomeMenuState menuState;
		private GameTime lastUpdateTime;

		// Distancia maxima al portal para que el menu siga abierto (un poco mas que su radio de activacion).
		private const float NearPortalDistance = 110f;

		public override void Load()
		{
			if (Main.dedServ)
				return;

			menuState = new MagikBiomeMenuState();
			menuState.Activate();
			menuInterface = new UserInterface();
		}

		public override void Unload()
		{
			menuInterface = null;
			menuState = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (menuInterface == null)
				return;

			lastUpdateTime = gameTime;

			Player player = Main.LocalPlayer;
			if (Main.gameMenu || player == null)
			{
				if (menuInterface.CurrentState != null)
					menuInterface.SetState(null);
				return;
			}

			MagikKittyPlayer mp = player.GetModPlayer<MagikKittyPlayer>();

			// Si mueres con el menu abierto, se cierra.
			if (mp.magikBiomeMenuOpen && (!player.active || player.dead))
				mp.magikBiomeMenuOpen = false;

			// Si el portal ya no existe (se cierra solo a los 20 s) o te has alejado de el,
			// el menu se cierra tambien.
			if (mp.magikBiomeMenuOpen && !IsNearHellPortal(player))
				mp.magikBiomeMenuOpen = false;
			bool shouldBeOpen = mp.magikBiomeMenuOpen;
			

			if (shouldBeOpen && menuInterface.CurrentState == null)
				menuInterface.SetState(menuState);
			else if (!shouldBeOpen && menuInterface.CurrentState != null)
				menuInterface.SetState(null);

			if (menuInterface.CurrentState != null)
				menuInterface.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (index == -1)
				return;

			layers.Insert(index, new LegacyGameInterfaceLayer(
				"MagikKittyMod: Menu de biomas",
				() =>
				{
					if (menuInterface?.CurrentState != null && lastUpdateTime != null)
						menuInterface.Draw(Main.spriteBatch, lastUpdateTime);
					return true;
				},
				InterfaceScaleType.UI));
		}

		public static float GetNearbyPortalTimeFraction()
		{
			int portalType = ModContent.ProjectileType<MagikHellPortal>();
			Player player = Main.LocalPlayer;
			float best = 0f;
			float bestDist = float.MaxValue;

			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile p = Main.projectile[i];
				if (!p.active || p.type != portalType)
					continue;

				float dist = Vector2.Distance(p.Center, player.Center);
				if (dist > NearPortalDistance || dist >= bestDist)
					continue;

				bestDist = dist;
				best = MathHelper.Clamp(p.timeLeft / (float)MagikHellPortal.LifeTimes, 0f, 1f);
			}

			return best;
		}

		private static bool IsNearHellPortal(Player player)
		{
			int portalType = ModContent.ProjectileType<MagikHellPortal>();

			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile projectile = Main.projectile[i];

				if (projectile.active && projectile.type == portalType
					&& Vector2.Distance(projectile.Center, player.Center) < NearPortalDistance)
					return true;
			}

			return false;
		}
	}

	// Pantalla del menu
	public class MagikBiomeMenuState : UIState
	{
		// 0 = recien abierto (transparente), 1 = totalmente visible.
		public static float Fade;
		public static float PortalTimeFraction;
		private const float PanelWidth = 264f;
		private const float ButtonWidth = 224f;
		private const float ButtonHeight = 30f;
		private const float ButtonGap = 6f;
		private const float HeaderHeight = 48f;
		private const float FooterHeight = 36f;

		// Nombre y color de cada bioma, en el mismo orden que MagikPortalHelper.TeleportToBiome
		// (el boton i viaja al bioma i + 1).
		private static readonly (Func<string> Name, Color Color)[] Biomes =
		{
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeForest"), new Color(110, 200, 90)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeJungle"), new Color(40, 165, 80)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeSnow"), new Color(175, 225, 255)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeDesert"), new Color(235, 195, 105)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeOcean"), new Color(60, 130, 225)),
			(() => WorldGen.crimson
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeCrimson")
				: Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeCorruption"),
				WorldGen.crimson ? new Color(205, 55, 65) : new Color(145, 85, 205)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeDungeon"), new Color(125, 135, 175)),
			(() => Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeHallow"), new Color(255, 170, 230)),
			(() => MagikSpots().HasCustomSpot
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeMySpot")
				: Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeMySpotEmpty"),
				new Color(240, 200, 80)),
			(() => MagikSpots().HasReturnPoint
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeReturnOrigin")
				: Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeReturnNoOrigin"),
				new Color(140, 230, 190)),
		};

		public override void OnInitialize()
		{
			float totalHeight = HeaderHeight + Biomes.Length * (ButtonHeight + ButtonGap) - ButtonGap + FooterHeight;

			var panel = new BiomePanel();
			panel.Width.Set(PanelWidth, 0f);
			panel.Height.Set(totalHeight, 0f);
			panel.HAlign = 0.5f;
			panel.VAlign = 0.45f;
			Append(panel);

			for (int i = 0; i < Biomes.Length; i++)
			{
				int biomeIndex = i;
				var button = new BiomeButton(
					Biomes[i].Name,
					() => KeyTextFor(biomeIndex),
					Biomes[i].Color,
					() => ChooseBiome(biomeIndex));

				button.Left.Set((PanelWidth - ButtonWidth) / 2f, 0f);
				button.Top.Set(HeaderHeight + i * (ButtonHeight + ButtonGap), 0f);
				button.Width.Set(ButtonWidth, 0f);
				button.Height.Set(ButtonHeight, 0f);
				panel.Append(button);
			}
		}

		public override void OnActivate()
		{
			Fade = 0f;
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			Fade = MathHelper.Min(1f, Fade + 0.12f);
			PortalTimeFraction = MagikBiomeMenuSystem.GetNearbyPortalTimeFraction();

		}

		// Tecla asignada al atajo de este bioma (se cambia en Controles > Controles de mods).
		private static string KeyTextFor(int index)
		{
			ModKeybind[] binds = MagikKittyMod.MagikBiomeKeybinds;
			if (binds != null && index < binds.Length && binds[index] != null)
			{
				List<string> keys = binds[index].GetAssignedKeys();
				if (keys.Count > 0)
					return keys[0];
			}
			return "-";
		}
		private static MagikSpotsPlayer MagikSpots()
		{
			return Main.LocalPlayer.GetModPlayer<MagikSpotsPlayer>();
		}

		private static void ChooseBiome(int index)
		{
			Player player = Main.LocalPlayer;
			MagikKittyPlayer mp = player.GetModPlayer<MagikKittyPlayer>();

			if (!mp.magikBiomeMenuOpen)
				return;

			mp.magikBiomeMenuOpen = false;
			SoundEngine.PlaySound(SoundID.MenuTick);
			MagikPortalHelper.TeleportToBiome(player, index + 1);
		}
	}

	// Marco del panel (dorado con detalles oscuros, como las barras de cooldown)

	public class BiomePanel : UIElement
	{
		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);

			// Evita que un clic sobre el menu tambien use el objeto que llevas en la mano.
			if (ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true;
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle r = GetDimensions().ToRectangle();
			float f = MagikBiomeMenuState.Fade;

			// Contorno oscuro, marco dorado, fondo.
			MenuDraw.Rect(spriteBatch, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), new Color(70, 45, 10) * f);
			MenuDraw.Rect(spriteBatch, r, new Color(205, 160, 55) * f);
			MenuDraw.Rect(spriteBatch, new Rectangle(r.X, r.Y, r.Width, 1), new Color(250, 215, 120) * f);
			MenuDraw.Rect(spriteBatch, MenuDraw.Deflate(r, 3), new Color(22, 14, 14) * (0.94f * f));

			// Barra de tiempo restante del portal: mismo ancho que el panel, justo encima del borde superior.
			// Se vacia de derecha a izquierda (el relleno empieza por la izquierda y se acorta).
			int barWidth = r.Width;
			int barHeight = 4;
			int barY = r.Y - barHeight - 2; // 2 px de separacion con el borde del panel

			// Fondo oscuro para que se lea la barra vacia.
			MenuDraw.Rect(spriteBatch, new Rectangle(r.X, barY, barWidth, barHeight), new Color(20, 14, 8) * (0.85f * f));
			int fillWidth = (int)(barWidth * MagikBiomeMenuState.PortalTimeFraction);
			if (fillWidth > 0)
			{
				MenuDraw.Rect(spriteBatch, new Rectangle(r.X, barY, fillWidth, barHeight), new Color(255, 215, 60) * f);
				// Brillo superior.
				MenuDraw.Rect(spriteBatch, new Rectangle(r.X, barY, fillWidth, 1), new Color(255, 245, 160) * (0.9f * f));
			}

			// Titulo y linea separadora.
			Utils.DrawBorderString(spriteBatch,
				Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeMenuTitle"),
				new Vector2(r.Center.X, r.Y + 24), new Color(255, 225, 140) * f, 1f, 0.5f, 0.5f);
			MenuDraw.Rect(spriteBatch, new Rectangle(r.X + 16, r.Y + 42, r.Width - 32, 1), new Color(205, 160, 55) * (0.7f * f));

			Utils.DrawBorderString(spriteBatch,
				Language.GetTextValue("Mods.MagikKittyMod.Messages.BiomeMenuHint"),
				new Vector2(r.Center.X, r.Bottom - 17), new Color(200, 200, 200) * f, 0.7f, 0.5f, 0.5f);
		}
	}

	// Boton de un bioma
	
	public class BiomeButton : UIElement
	{
		private readonly Func<string> label;
		private readonly Func<string> keyText;
		private readonly Color swatch;
		private readonly Action onClick;
		private bool wasHovering;

		public BiomeButton(Func<string> label, Func<string> keyText, Color swatch, Action onClick)
		{
			this.label = label;
			this.keyText = keyText;
			this.swatch = swatch;
			this.onClick = onClick;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);

			// Ignora clics durante el instante de aparicion, para no elegir sin querer.
			if (MagikBiomeMenuState.Fade < 0.6f)
				return;

			onClick?.Invoke();
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle r = GetDimensions().ToRectangle();
			float f = MagikBiomeMenuState.Fade;

			bool hover = IsMouseHovering && f > 0.6f;
			if (hover && !wasHovering)
				SoundEngine.PlaySound(SoundID.MenuTick);
			wasHovering = hover;

			// Marco y fondo: se iluminan al pasar el raton.
			Color border = hover ? new Color(255, 225, 140) : new Color(170, 125, 40);
			Color back = hover ? new Color(72, 46, 12) : new Color(34, 22, 16);

			MenuDraw.Rect(spriteBatch, r, border * f);
			MenuDraw.Rect(spriteBatch, MenuDraw.Deflate(r, 2), back * f);
			MenuDraw.Rect(spriteBatch, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, 1), Color.White * (hover ? 0.25f * f : 0.08f * f));

			// Cuadrito de color del bioma.
			Rectangle sw = new Rectangle(r.X + 8, r.Center.Y - 9, 18, 18);
			MenuDraw.Rect(spriteBatch, new Rectangle(sw.X - 1, sw.Y - 1, sw.Width + 2, sw.Height + 2), new Color(0, 0, 0) * (0.85f * f));
			MenuDraw.Rect(spriteBatch, sw, swatch * f);
			MenuDraw.Rect(spriteBatch, new Rectangle(sw.X, sw.Y, sw.Width, 4), Color.Lerp(swatch, Color.White, 0.45f) * f);

			// Nombre del bioma.
			Color textColor = hover ? new Color(255, 238, 175) : Color.White;
			Utils.DrawBorderString(spriteBatch, label(), new Vector2(r.X + 36, r.Center.Y), textColor * f, 0.85f, 0f, 0.5f);

			// Tecla de atajo.
			Rectangle badge = new Rectangle(r.Right - 36, r.Center.Y - 10, 28, 20);
			MenuDraw.Rect(spriteBatch, badge, new Color(170, 125, 40) * (0.9f * f));
			MenuDraw.Rect(spriteBatch, MenuDraw.Deflate(badge, 1), new Color(12, 8, 8) * (0.85f * f));
			Utils.DrawBorderString(spriteBatch, keyText(), new Vector2(badge.Center.X, badge.Center.Y), new Color(255, 225, 140) * f, 0.7f, 0.5f, 0.5f);
		}
	}

	internal static class MenuDraw
	{
		public static void Rect(SpriteBatch spriteBatch, Rectangle rect, Color color)
		{
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, rect, color);
		}

		public static Rectangle Deflate(Rectangle r, int amount)
		{
			return new Rectangle(r.X + amount, r.Y + amount, r.Width - amount * 2, r.Height - amount * 2);
		}
	}
}