using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using MagikKittyMod.Common.Configs;
using MagikKittyMod.Common.Players;
using Terraria.Localization;

namespace MagikKittyMod.Common.Systems
{
	// Dibuja las barras de cooldown encima del personaje mientras lleve puesto
	// el accesorio correspondiente.
	//
	// Cada habilidad principal tiene SU PROPIA interfaz (4 PNG en Content/UI/):
	//   MagikMarco.png / MagikRelleno.png  -> marco amarillo-negro, relleno naranja claro -> oscuro
	//   KittyMarco.png / KittyRelleno.png  -> marco amarillo-negro, relleno morado claro -> oscuro
	//
	// "Discos de paso" (dash de Magik) usa una barra fina amarilla SIN marco,
	// dibujada con codigo justo debajo de la barra de Magik.
	public class CooldownUISystem : ModSystem
	{
		// Altura que ocupa cada barra apilada (texto + marco + separacion).
		private const int StackStep = 30;

		// Distancia entre la cabeza del jugador y la primera barra.
		private const float HeadOffset = 9f; //18 original (soy el real)

		// Barra fina de Discos de paso (medidas en pixeles "de imagen", antes de escalar).
		private const float DashBarHeight = 3f;     // grosor de la barra
		private const float DashBarTopOffset = 4f;  // cuanto sube su borde superior respecto al ancla
		private const float DashLift = 6f;          // cuanto se suben las demas barras para hacerle sitio

		// Una "piel" = marco + relleno + donde empieza el relleno dentro del marco.
		private class BarSkin
		{
			public Asset<Texture2D> Frame;
			public Asset<Texture2D> Fill;

			// Posicion del relleno dentro del marco, en pixeles de la imagen del marco.
			public int FillOffsetX;
			public int FillOffsetY;

			public BarSkin(string framePath, string fillPath, int offsetX, int offsetY)
			{
				Frame = ModContent.Request<Texture2D>(framePath);
				Fill = ModContent.Request<Texture2D>(fillPath);
				FillOffsetX = offsetX;
				FillOffsetY = offsetY;
			}

			public bool IsLoaded => Frame.IsLoaded && Fill.IsLoaded;
		}

		private static BarSkin magikSkin;
		private static BarSkin kittySkin;

		public override void Load()
		{
			if (Main.dedServ)
				return;

			// Rutas: "NombreDelMod/carpeta/archivo" sin .png
			// Los dos numeros finales son el desplazamiento del relleno dentro del marco.
			magikSkin = new BarSkin("MagikKittyMod/Content/UI/MagikMarco", "MagikKittyMod/Content/UI/MagikRelleno", 3, 3);
			kittySkin = new BarSkin("MagikKittyMod/Content/UI/KittyMarco", "MagikKittyMod/Content/UI/KittyRelleno", 3, 3);
		}

		public override void Unload()
		{
			magikSkin = null;
			kittySkin = null;
		}

		public override void PostDrawInterface(SpriteBatch spriteBatch)
		{
			Player player = Main.LocalPlayer;

			if (Main.gameMenu || player == null || !player.active || player.dead)
				return;

			MagikKittyPlayer mp = player.GetModPlayer<MagikKittyPlayer>();

			if (!mp.magikAccessoryEquipped && !mp.kittyAccessoryEquipped)
				return;
			// Mientras esta abierto el menu de biomas, se ocultan todas las barras para no taparlo.
			if (mp.magikBiomeMenuOpen)
				return;
			// Reiniciar el spriteBatch con PointClamp para que el pixel art no se vea borroso.
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
				DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);

			int level = 0;

			// Si hay barra fina de Discos de paso, las barras con marco se suben un poco para hacerle sitio.
			float lift = mp.magikAccessoryEquipped ? DashLift : 0f;

			if (mp.magikAccessoryEquipped)
			{
				float pct = 1f - mp.magikCooldown / (float)MagikKittyPlayer.MagikCooldownMax;
				DrawCooldownBar(spriteBatch, player, magikSkin, level++, pct, pct >= 1f, lift);

				// Barra fina amarilla de Discos de paso, debajo de la de Magik.
				float dashPct = 1f - mp.magikDashCooldown / (float)MagikKittyPlayer.MagikDashCooldownMax;
				DrawDashBar(spriteBatch, player, dashPct);
			}

			if (mp.kittyAccessoryEquipped)
			{
				// Mientras la fase esta activa, la barra se vacia con el tiempo restante.
				// Despues, se llena con el cooldown.
				float pct = mp.kittyPhasing
					? mp.kittyPhaseTimer / (float)MagikKittyPlayer.KittyPhaseDuration
					: 1f - mp.kittyCooldown / (float)MagikKittyPlayer.KittyCooldownMax;

				bool ready = !mp.kittyPhasing && mp.kittyCooldown <= 0;
				DrawCooldownBar(spriteBatch, player, kittySkin, level++, pct, ready, lift);
			}

			// Devolver el spriteBatch a su estado normal de la interfaz.
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
				DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);
		}

		// Punto en pantalla justo encima de la cabeza (respetando el zoom) y la escala
		// final de las barras: configuracion x zoom de la camara / escala de interfaz.
		private static void GetAnchor(Player player, out Vector2 screen, out float scale)
		{
			float configScale = MathHelper.Max(1f, ModContent.GetInstance<CooldownConfig>().BarScale);
			float zoom = Main.GameViewMatrix.Zoom.X;
			scale = configScale * zoom / Main.UIScale;

			Vector2 world = player.Top + new Vector2(0f, player.gfxOffY - HeadOffset);
			screen = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix) / Main.UIScale;
		}

		private void DrawCooldownBar(SpriteBatch spriteBatch, Player player, BarSkin skin, int level, float pct, bool ready, float lift)
		{
			// Si todavia no has puesto las imagenes, no dibuja nada (y no da error).
			if (skin == null || !skin.IsLoaded)
				return;

			GetAnchor(player, out Vector2 screen, out float scale);
			screen.Y -= (level * StackStep + lift) * scale;

			pct = MathHelper.Clamp(pct, 0f, 1f);

			Texture2D frame = skin.Frame.Value;
			Texture2D fill = skin.Fill.Value;

			float frameW = frame.Width * scale;
			float frameH = frame.Height * scale;

			// La base del marco queda anclada sobre la cabeza; el marco crece hacia arriba.
			Vector2 pos = new Vector2((int)(screen.X - frameW / 2f), (int)(screen.Y - frameH));

			// 1) Marco escalado.
			spriteBatch.Draw(frame, pos, null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

			// 2) Relleno escalado y recortado de izquierda a derecha segun el progreso.
			int fillWidth = (int)(fill.Width * pct);
			if (fillWidth > 0)
			{
				Rectangle source = new Rectangle(0, 0, fillWidth, fill.Height);
				Vector2 fillPos = pos + new Vector2(skin.FillOffsetX, skin.FillOffsetY) * scale;
				spriteBatch.Draw(fill, fillPos, source, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
			}

			// 3) Texto: sigue el zoom de la camara, pero no depende del tamano de la configuracion.
			float textScale = Main.GameViewMatrix.Zoom.X / Main.UIScale;
			string text = ready
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.CooldownReady")
				: $"{(int)(pct * 100)}/100";
			Utils.DrawBorderString(spriteBatch, text, new Vector2(pos.X + frameW / 2f, pos.Y - 16f * textScale),
				ready ? Color.White : Color.Silver, 0.8f * textScale, 0.5f, 0f);
		}

		// Barra fina amarilla de "Discos de paso": sin marco, solo un fondo oscuro
		// translucido para que se lea y el relleno amarillo que se llena con el cooldown.
		private void DrawDashBar(SpriteBatch spriteBatch, Player player, float pct)
		{
			GetAnchor(player, out Vector2 screen, out float scale);

			pct = MathHelper.Clamp(pct, 0f, 1f);
			bool ready = pct >= 1f;

			// Mismo ancho que el relleno de la barra de Magik.
			int innerWidth = (magikSkin != null && magikSkin.IsLoaded) ? magikSkin.Fill.Value.Width : 40;

			int w = (int)(innerWidth * scale);
			int h = System.Math.Max(2, (int)(DashBarHeight * scale));
			int x = (int)(screen.X - w / 2f);
			int y = (int)(screen.Y - DashBarTopOffset * scale);

			Texture2D pixel = TextureAssets.MagicPixel.Value;

			// Fondo (no es un marco: solo oscurece lo justo para que se vea la barra vacia).
			spriteBatch.Draw(pixel, new Rectangle(x, y, w, h), Color.Black * 0.55f);

			int fillW = (int)(w * pct);
			if (fillW > 0)
			{
				Color yellow = ready ? new Color(255, 240, 120) : new Color(255, 215, 50);
				spriteBatch.Draw(pixel, new Rectangle(x, y, fillW, h), yellow);

				// Linea de brillo en la parte de arriba.
				int highlight = System.Math.Max(1, (int)scale);
				spriteBatch.Draw(pixel, new Rectangle(x, y, fillW, highlight), new Color(255, 250, 190) * 0.8f);
			}
		}
	}
}