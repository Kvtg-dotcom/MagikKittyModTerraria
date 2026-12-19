using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;

namespace MagikKittyMod.Content.Projectiles
{
	// Hoja espectral que dispara la Alma-Espada (Soulsword) al golpear.
	// Es un tajo luminoso (sprite suave, no pixel art) con nucleo blanco, halo amarillo,
	// lineas de velocidad y destellos. Apunta hacia donde vuela (el PNG esta dibujado
	// mirando a la derecha).
	public class SoulswordProjectile : ModProjectile
	{
		// 4 fotogramas apilados en vertical en el PNG (192x256 cada uno).
		private const int FrameCount = 4;

		// El AI corre 2 veces por tick (extraUpdates = 1), por eso 2 = un cambio cada tick.
		private const int TicksPerFrame = 2;

		// Curva central del tajo, en pixeles respecto al centro del sprite y apuntando
		// a la derecha (se rota con el proyectil). La colision sigue esta curva en vez
		// de un rectangulo, asi la hitbox encaja con el nucleo brillante del tajo.
		private static readonly Vector2[] Arc =
		{
			new Vector2( 0.6f, 25f),
			new Vector2( 4.7f, 15f),
			new Vector2( 6.0f,   0f),
			new Vector2( 4.7f,  -15f),
			new Vector2( 0.6f,  -25f),
		};

		// Grosor de la zona que hace dano (el nucleo mide unos 20 px en el centro).
		private const float ArcThickness = 18f;

		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = FrameCount;

			// Guarda las posiciones anteriores para dibujar la estela.
			ProjectileID.Sets.TrailCacheLength[Type] = 8;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			// Tamano de respaldo: el dano real lo decide Colliding().
			Projectile.width = 32;
			Projectile.height = 32;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.friendly = true;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.penetrate = 3;
			Projectile.timeLeft = 25;
			Projectile.extraUpdates = 1;

			// 1 = tamano original. Para hacerlo mas pequeno o grande (el dibujo, la
			// colision y la estela escalan juntos) cambia este valor, por ejemplo 0.7f.
			Projectile.scale = 1f;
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

			// Ilumina el entorno con luz amarilla.
			Lighting.AddLight(Projectile.Center, 1f, 0.85f, 0.25f);

			// Chispas amarillas a lo largo de la curva del tajo.
			if (Main.rand.NextBool(2))
			{
				Vector2 spot = Projectile.Center + (Arc[Main.rand.Next(Arc.Length)] * Projectile.scale).RotatedBy(Projectile.rotation);
				int d = Dust.NewDust(spot - new Vector2(4f), 8, 8, DustID.YellowTorch, 0f, 0f, 100, default, 1.1f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 0.3f;
			}
		}

		// La hitbox sigue la curva del tajo (varios segmentos rotados con el proyectil)
		// en lugar de un cuadrado fijo.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 0; i < Arc.Length - 1; i++)
			{
				Vector2 a = Projectile.Center + (Arc[i] * Projectile.scale).RotatedBy(Projectile.rotation);
				Vector2 b = Projectile.Center + (Arc[i + 1] * Projectile.scale).RotatedBy(Projectile.rotation);

				float collisionPoint = 0f;
				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, ArcThickness * Projectile.scale, ref collisionPoint))
					return true;
			}

			return false;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
    		// 1. Calcular el punto de colisión (posición antes del impacto)
    		Vector2 hitPos = Projectile.Center - oldVelocity;

    		// 2. Generar partículas con Dust.NewDustPerfect (posición y velocidad precisas)
    		for (int i = 0; i < 16; i++)
    		{
        		Vector2 vel = Main.rand.NextVector2Circular(4f, 4f);
        		Dust d = Dust.NewDustPerfect(
           	 		hitPos,
            		DustID.YellowTorch,
            		vel,
            		100,          // alpha
            		default,      // color
            		1.6f          // scale (dentro del rango recomendado)
        		);
        		d.noGravity = true;
        		d.velocity *= 1.8f;
    		}

    		// 3. Iluminación y sonido
    		Lighting.AddLight(hitPos, 1f, 0.85f, 0.25f);
    		SoundEngine.PlaySound(SoundID.Item10, hitPos);

    		return true; // destruir el proyectil
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			int frameH = tex.Height / Main.projFrames[Type];
			Rectangle src = new Rectangle(0, frameH * Projectile.frame, tex.Width, frameH);
			Vector2 origin = src.Size() / 2f;

			// Se desvanece al final de su vida.
			float fade = MathHelper.Clamp(Projectile.timeLeft / 8f, 0f, 1f);

			// Un color con alfa 0 se dibuja ADITIVO (suma luz). Un color con alfa normal se
			// dibuja con mezcla normal. Combinar los dos da el aspecto luminoso: de noche
			// brilla, y de dia conserva el amarillo en vez de quedarse blanco.

			// 1) Estela: copias anteriores aditivas, cada vez mas tenues.
			for (int i = Projectile.oldPos.Length - 1; i >= 1; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
					continue;

				float t = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 p = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				Main.EntitySpriteDraw(tex, p, src, new Color(255, 200, 70, 0) * (0.25f * t * fade), Projectile.rotation,
					origin, Projectile.scale, SpriteEffects.None, 0);
			}

			Vector2 pos = Projectile.Center - Main.screenPosition;

			// 2) Halo ancho, aditivo y tintado de naranja.
			Main.EntitySpriteDraw(tex, pos, src, new Color(255, 170, 50, 0) * (0.45f * fade), Projectile.rotation,
				origin, Projectile.scale * 1.3f, SpriteEffects.None, 0);

			// 3) Cuerpo del tajo, con mezcla normal y a pleno brillo (sin oscurecerse con el entorno).
			Main.EntitySpriteDraw(tex, pos, src, Color.White * fade, Projectile.rotation,
				origin, Projectile.scale, SpriteEffects.None, 0);

			// 4) Refuerzo aditivo suave para que el nucleo "queme".
			Main.EntitySpriteDraw(tex, pos, src, new Color(255, 220, 120, 0) * (0.3f * fade), Projectile.rotation,
				origin, Projectile.scale, SpriteEffects.None, 0);

			return false;
		}
	}
}