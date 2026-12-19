using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Buffs;

namespace MagikKittyMod.Content.Projectiles
{
	// El propio Lockheed volando junto al jugador. Es una mascota decorativa
	// (no ataca), con un movimiento simple de "seguir y flotar" al lado del jugador.
		public class LockheedPet : ModProjectile
	{
		// Nº de fotogramas del vuelo (apilados en vertical en el spritesheet,
		// todos del mismo alto) y cuántos ticks se espera antes de pasar al
		// siguiente. Si dibujas más o menos fotogramas, solo hay que cambiar
		// este número (y el alto del placeholder en make_placeholders.py).
		private const int FrameCount = 4;
		private const int TicksPerFrame = 6;

		public override void SetStaticDefaults()
		{
			Main.projFrames[Projectile.type] = FrameCount;
		}

		public override void SetDefaults()
		{
			Projectile.width = 26;
			Projectile.height = 26;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 18000;
			Projectile.netImportant = true;
			Projectile.DamageType = DamageClass.Default;
		}

		public override bool? CanDamage() => false;

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead || !owner.HasBuff(ModContent.BuffType<LockheedBuff>()))
			{
				Projectile.Kill();
				return;
			}

			// Punto en el que "flota" Lockheed: un poco detrás y por encima del
			// jugador. Usamos owner.direction (hacia dónde mira EL JUGADOR), no
			// Projectile.direction (hacia dónde mira Lockheed): usar la suya
			// propia creaba un bucle — cambiaba de dirección, eso movía el
			// punto al que volar, eso cambiaba su velocidad, y eso volvía a
			// cambiar su dirección sin parar. Por eso, quieto, el sprite se
			// volteaba de un lado a otro una y otra vez.
			Vector2 idleOffset = new Vector2(-owner.direction * 40f, -50f);
			Vector2 targetPos = owner.Center + idleOffset;
			Vector2 toTarget = targetPos - Projectile.Center;
			float distance = toTarget.Length();

			if (distance > 700f)
			{
				// Si se queda muy atrás (p. ej. tras un teletransporte), lo recolocamos junto al jugador.
				Projectile.Center = owner.Center;
			}
			else if (distance > 4f)
			{
				toTarget.Normalize();
				float speed = MathHelper.Clamp(distance / 12f, 2f, 14f);
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget * speed, 0.1f);
			}
			else
			{
				Projectile.velocity *= 0.9f;
			}

			// Un pequeño margen antes de voltear el sprite, para que
			// variaciones mínimas de velocidad mientras está casi parado no
			// lo hagan parpadear entre mirar a la izquierda y a la derecha.
			if (distance > 4f)
			{
				// Volando hacia el punto de reposo: mira hacia donde se
				// mueve, con un pequeño margen para no parpadear entre
				// izquierda y derecha por velocidades mínimas.
				if (Projectile.velocity.X > 0.15f)
				{
					Projectile.direction = 1;
					Projectile.spriteDirection = 1;
				}
				else if (Projectile.velocity.X < -0.15f)
				{
					Projectile.direction = -1;
					Projectile.spriteDirection = -1;
				}
			}
			else
			{
				// Ya está flotando quieto en su sitio: mira hacia el mismo
				// lado que el jugador. Antes, aquí se quedaba con la
				// dirección de la última vez que se movió al acercarse, y
				// esa dependía de desde qué lado hubiera llegado — por eso
				// a veces se quedaba mirando "hacia atrás" sin motivo.
				Projectile.direction = owner.direction;
				Projectile.spriteDirection = owner.direction;
			}

			Projectile.rotation = Projectile.velocity.X * 0.02f;

			// Animación de vuelo: avanza un fotograma cada TicksPerFrame
			// ticks, dando la vuelta al llegar al último.
			Projectile.frameCounter++;
			if (Projectile.frameCounter >= TicksPerFrame)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % FrameCount;
			}

			if (Main.rand.NextBool(6))
				Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.PurpleTorch, 0f, 0f, 150, default, 0.7f);
		}
	}
}