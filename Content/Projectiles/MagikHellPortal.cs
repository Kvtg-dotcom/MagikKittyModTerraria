using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using Terraria.Localization;

namespace MagikKittyMod.Content.Projectiles
{
	// Portal del Inframundo para viajar a la superficie.
	//
	//  - El DUENO del portal (quien uso la habilidad) ve el menu de biomas al acercarse y
	//    elige el destino.
	//  - Los DEMAS jugadores no eligen: al entrar en el portal viajan al destino que haya
	//    elegido el dueno. Si todavia no lo ha elegido, esperan.
	//
	// El destino elegido se guarda en Projectile.ai[0] y ai[1] (X e Y del sitio de llegada).
	// Mientras valen 0 es que no se ha elegido nada. Como el proyectil se sincroniza entre
	// jugadores, todos reciben el destino sin necesidad de mensajes extra, y desaparece
	// solo cuando el portal se cierra.
	public class MagikHellPortal : ModProjectile
	{
		private const float ActivationRadius = 90f;

		// El portal se cierra solo pasado este tiempo (20 segundos).
		private const int LifeTime = 20 * 60;

		// Animacion: 8 fotogramas apilados en vertical en el PNG.
		private const int FrameCount = 8;
		private const int TicksPerFrame = 6;

		public const int LifeTimes = 20 * 60;
		public override string Texture => "MagikKittyMod/Content/Projectiles/MagikHellPortal";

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
			if (++Projectile.frameCounter >= TicksPerFrame)
			{
				Projectile.frameCounter = 0;
				if (++Projectile.frame >= FrameCount)
					Projectile.frame = 0;
			}

			// Ilumina el entorno con luz rojiza.
			Lighting.AddLight(Projectile.Center, 1f, 0.35f, 0.15f);

			if (Main.rand.NextBool(4))
			{
				int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.RedTorch, 0f, 0f, 100, default, 1.3f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 0.3f;
			}

			Player localPlayer = Main.player[Main.myPlayer];
			if (!localPlayer.active || localPlayer.dead)
				return;

			var modPlayer = localPlayer.GetModPlayer<MagikKittyPlayer>();
			if (modPlayer.magikPortalImmunity > 0)
				return;

			bool near = Vector2.Distance(localPlayer.Center, Projectile.Center) < ActivationRadius;

			// ---------- El dueno del portal: elige destino en el menu ----------
			if (Projectile.owner == Main.myPlayer)
			{
				if (near)
				{
					var spots = localPlayer.GetModPlayer<MagikSpotsPlayer>();

					// No se reabre mientras se espera la respuesta del servidor a un destino ya elegido.
					if (!modPlayer.magikBiomeMenuOpen && spots.biomeRequestPendingTicks <= 0)
					{
						modPlayer.magikBiomeMenuOpen = true;
						SoundEngine.PlaySound(SoundID.MenuOpen);
					}
				}
				else if (modPlayer.magikBiomeMenuOpen)
				{
					// Te alejaste del portal sin elegir: se cancela el menu.
					modPlayer.magikBiomeMenuOpen = false;
				}

				return;
			}

			// ---------- Los demas jugadores: viajan al destino que elija el dueno ----------
			if (!near)
				return;

			Player owner = Main.player[Projectile.owner];
			bool destinationChosen = Projectile.ai[0] != 0f || Projectile.ai[1] != 0f;

			if (destinationChosen)
			{
				// Si ya hay un viaje en marcha (esperando el terreno del destino), no se repite.
				if (localPlayer.GetModPlayer<MagikSpotsPlayer>().pendingTravelTicks > 0)
					return;

				Main.NewText(
					Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalTravelToOwnerDestination", owner.name),
					150, 100, 255
				);
				MagikPortalHelper.TravelTo(localPlayer, new Vector2(Projectile.ai[0], Projectile.ai[1]), fromMenu: true);
				return;
			}

			// Todavia no ha elegido: se espera (con el aviso limitado para no llenar el chat).
			var waiting = localPlayer.GetModPlayer<MagikSpotsPlayer>();
			if (waiting.waitMessageCooldown <= 0)
			{
				Main.NewText(
					Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalWaitForOwner", owner.name),
					255, 190, 80
				);
				waiting.waitMessageCooldown = 5 * 60;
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
			Main.EntitySpriteDraw(tex, pos, src, new Color(255, 80, 40, 0) * 0.6f * pulse,
				0f, origin, scale * 1.15f, SpriteEffects.None, 0);

			// Portal a pleno brillo, ignorando la luz del entorno.
			Main.EntitySpriteDraw(tex, pos, src, Color.White,
				0f, origin, scale, SpriteEffects.None, 0);

			return false;
		}
	}
}