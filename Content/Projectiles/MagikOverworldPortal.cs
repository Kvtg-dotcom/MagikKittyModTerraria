using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using Terraria.Localization;

namespace MagikKittyMod.Content.Projectiles
{
	// Portal normal (en la superficie): lleva al Inframundo a cualquier jugador que entre.
	// El destino (sitio del Inframundo) viaja en Projectile.ai[0] y ai[1].
	public class MagikOverworldPortal : ModProjectile
	{
		private const float ActivationRadius = 90f;

		// El portal se cierra solo pasado este tiempo (20 segundos).
		private const int LifeTime = 20 * 60;

		// Animacion: 8 fotogramas apilados en vertical en el PNG.
		private const int FrameCount = 8;
		private const int TicksPerFrame = 6;

		public override string Texture => "MagikKittyMod/Content/Projectiles/MagikOverworldPortal";

		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = FrameCount;
		}

		public override void SetDefaults()
		{
			Projectile.width = 64;
			Projectile.height = 64;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTime;
			Projectile.netImportant = true;
			Projectile.alpha = 0;
		}

		public override bool? CanDamage() => false;

		public override bool CanHitPlayer(Player target) => false;

		public override void AI()
		{
			// Ya no rotamos el sprite: el giro del remolino y de las runas
			// va dibujado dentro de la propia animacion.
			if (++Projectile.frameCounter >= TicksPerFrame)
			{
				Projectile.frameCounter = 0;
				if (++Projectile.frame >= FrameCount)
					Projectile.frame = 0;
			}

			// Ilumina el entorno con luz dorada.
			Lighting.AddLight(Projectile.Center, 1f, 0.7f, 0.25f);

			if (Main.rand.NextBool(4))
			{
				int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.YellowTorch, 0f, 0f, 100, default, 1.3f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 0.3f;
			}

			// Comprobamos el jugador LOCAL de este cliente (no solo a quien creo el
			// portal), para que cualquiera pueda usarlo en multijugador.
			Player localPlayer = Main.player[Main.myPlayer];
			if (!localPlayer.active || localPlayer.dead)
				return;

			var modPlayer = localPlayer.GetModPlayer<MagikKittyPlayer>();
			if (modPlayer.magikPortalImmunity > 0)
				return;

			// Si ya hay un viaje en marcha (esperando a que el servidor mande el terreno
			// del destino), no se vuelve a activar.
			var spots = localPlayer.GetModPlayer<MagikSpotsPlayer>();
			if (spots.pendingTravelTicks > 0)
				return;

			if (Vector2.Distance(localPlayer.Center, Projectile.Center) < ActivationRadius)
			{
				Vector2 destination = new Vector2(Projectile.ai[0], Projectile.ai[1]);
				Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalActivated"), 150, 100, 255);

				// "Volver al origen" te devolvera al sitio desde el que entraste.
				spots.RememberReturnPoint(localPlayer.Center);

				// En multijugador espera a tener cargado el terreno del Inframundo antes de viajar.
				MagikPortalHelper.TravelTo(localPlayer, destination, fromMenu: false);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			int frameH = tex.Height / Main.projFrames[Type];
			Rectangle src = new Rectangle(0, frameH * Projectile.frame, tex.Width, frameH);
			Vector2 origin = src.Size() / 2f;
			Vector2 pos = Projectile.Center - Main.screenPosition;

			// Aparece creciendo (15 ticks) y se cierra encogiendo (20 ticks) al final.
			float appear = MathHelper.Clamp((LifeTime - Projectile.timeLeft) / 15f, 0f, 1f);
			float vanish = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
			float scale = Projectile.scale * Math.Min(appear, vanish);
			if (scale <= 0f)
				return false;

			float pulse = 0.9f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 6f);

			// Halo: copia mas grande con alfa 0 = se dibuja aditiva (suma luz).
			Main.EntitySpriteDraw(tex, pos, src, new Color(255, 170, 60, 0) * 0.6f * pulse,
				0f, origin, scale * 1.15f, SpriteEffects.None, 0);

			// Portal a pleno brillo, ignorando la luz del entorno.
			Main.EntitySpriteDraw(tex, pos, src, Color.White,
				0f, origin, scale, SpriteEffects.None, 0);

			return false;
		}
	}
}