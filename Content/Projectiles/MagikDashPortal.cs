using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Projectiles
{
	// Portal efimero de la habilidad "Discos de paso": aparece en el punto de
	// salida y en el de llegada del dash, dura 2 segundos y se cierra solo.
	// No hace nada al tocarlo: es puramente visual.
	public class MagikDashPortal : ModProjectile
	{
		// El portal dura 2 segundos.
		private const int LifeTime = 2 * 60;

		// Animacion: 8 fotogramas apilados en vertical en el PNG.
		private const int FrameCount = 8;
		private const int TicksPerFrame = 5;

		// Reutiliza el sprite del portal del Inframundo.
		// (Para usar el dorado, cambia "MagikHellPortal" por "MagikOverworldPortal".)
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

			Lighting.AddLight(Projectile.Center, 1f, 0.35f, 0.15f);

			if (Main.rand.NextBool(3))
			{
				int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.RedTorch, 0f, 0f, 100, default, 1.2f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 0.3f;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			int frameH = tex.Height / Main.projFrames[Type];
			Rectangle src = new Rectangle(0, frameH * Projectile.frame, tex.Width, frameH);
			Vector2 origin = src.Size() / 2f;
			Vector2 pos = Projectile.Center - Main.screenPosition;

			// Se abre rapido (8 ticks) y se cierra encogiendo (25 ticks) al final.
			float appear = MathHelper.Clamp((LifeTime - Projectile.timeLeft) / 8f, 0f, 1f);
			float vanish = MathHelper.Clamp(Projectile.timeLeft / 25f, 0f, 1f);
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