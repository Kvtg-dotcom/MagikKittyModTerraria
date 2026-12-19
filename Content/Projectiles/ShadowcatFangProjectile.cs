using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Projectiles
{
	// Colmillo espectral de Kitty: un tajo violeta y blanco con dos "garras"
	// fantasma detras, que apunta hacia donde vuela (el PNG mira a la derecha).
	public class ShadowcatFangProjectile : ModProjectile
	{
		// 4 fotogramas apilados en vertical en el PNG (48x56 cada uno).
		private const int FrameCount = 4;

		// El AI corre 2 veces por tick (extraUpdates = 1), por eso 2 = un cambio cada tick.
		private const int TicksPerFrame = 2;

		// Curva central del colmillo, en pixeles respecto al centro del sprite y
		// apuntando a la derecha (se rota con el proyectil). La colision sigue
		// esta curva en vez de un rectangulo, asi la hitbox encaja con lo que se ve.
		private static readonly Vector2[] Arc =
		{
			new Vector2(-3.5f, -22f),
			new Vector2( 2.3f, -14f),
			new Vector2( 4.7f,  -7f),
			new Vector2( 5.5f,   0f),
			new Vector2( 4.7f,   7f),
			new Vector2( 2.3f,  14f),
			new Vector2(-3.5f,  22f),
		};

		// Grosor de la zona que hace dano (el colmillo mide 9 px en el centro).
		private const float ArcThickness = 8f;

		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = FrameCount;

			// Guarda las posiciones anteriores para dibujar la estela.
			ProjectileID.Sets.TrailCacheLength[Type] = 6;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			// Tamano de respaldo: el dano real lo decide Colliding().
			Projectile.width = 32;
			Projectile.height = 32;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.friendly = true;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 20;
			Projectile.extraUpdates = 1;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();

			if (++Projectile.frameCounter >= TicksPerFrame)
			{
				Projectile.frameCounter = 0;
				if (++Projectile.frame >= FrameCount)
					Projectile.frame = 0;
			}

			// Ilumina el entorno con luz violeta.
			Lighting.AddLight(Projectile.Center, 0.55f, 0.35f, 0.9f);

			// Particulas violetas a lo largo de la curva del colmillo.
			if (Main.rand.NextBool(2))
			{
				Vector2 spot = Projectile.Center + Arc[Main.rand.Next(Arc.Length)].RotatedBy(Projectile.rotation);
				int d = Dust.NewDust(spot - new Vector2(4f), 8, 8, DustID.PurpleTorch, 0f, 0f, 100, default, 1f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 0.3f;
			}
		}

		// La hitbox sigue la curva del colmillo (varios segmentos rotados con el proyectil)
		// en lugar de un cuadrado fijo.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 0; i < Arc.Length - 1; i++)
			{
				Vector2 a = Projectile.Center + Arc[i].RotatedBy(Projectile.rotation) * Projectile.scale;
				Vector2 b = Projectile.Center + Arc[i + 1].RotatedBy(Projectile.rotation) * Projectile.scale;

				float collisionPoint = 0f;
				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, ArcThickness * Projectile.scale, ref collisionPoint))
					return true;
			}

			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			int frameH = tex.Height / Main.projFrames[Type];
			Rectangle src = new Rectangle(0, frameH * Projectile.frame, tex.Width, frameH);
			Vector2 origin = src.Size() / 2f;

			// Se desvanece al final de su vida.
			float fade = MathHelper.Clamp(Projectile.timeLeft / 6f, 0f, 1f);

			// Alfa 0 = se dibuja aditivo (suma luz), que es lo que da el brillo.
			Color glow = new Color(165, 110, 255, 0);

			// Estela: copias anteriores cada vez mas tenues.
			for (int i = Projectile.oldPos.Length - 1; i >= 1; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
					continue;

				float t = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 p = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				Main.EntitySpriteDraw(tex, p, src, glow * (0.3f * t * fade), Projectile.rotation,
					origin, Projectile.scale * (0.85f + 0.15f * t), SpriteEffects.None, 0);
			}

			Vector2 pos = Projectile.Center - Main.screenPosition;

			// Halo exterior (mas suave que el de Magik).
			Main.EntitySpriteDraw(tex, pos, src, glow * (0.45f * fade), Projectile.rotation,
				origin, Projectile.scale * 1.2f, SpriteEffects.None, 0);

			// Colmillo a pleno brillo, sin oscurecerse con la luz del entorno.
			Main.EntitySpriteDraw(tex, pos, src, Color.White * fade, Projectile.rotation,
				origin, Projectile.scale, SpriteEffects.None, 0);

			return false;
		}
	}
}