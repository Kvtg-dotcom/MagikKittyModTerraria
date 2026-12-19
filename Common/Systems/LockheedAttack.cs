using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Projectiles;
using Terraria.Localization;

namespace MagikKittyMod.Common.Systems
{
	// Le anade a Lockheed (la mascota) un ataque: cuando detecta un enemigo a unos
	// 25 bloques, vuela hacia el, se queda a unos 3 bloques de su borde, lo mira y le
	// escupe llamaradas. Cuando el enemigo muere (o se aleja demasiado) vuelve con el
	// jugador. Se engancha a LockheedPet sin modificar su codigo: mientras ataca,
	// este script toma el control del movimiento y de hacia donde mira, y cuando no
	// ataca no toca nada y la mascota se comporta como siempre.
	//
	// Ademas, el dano de las llamas depende del nivel de Lockheed (ver LockheedStats y
	// LockheedPlayer) y encima de la mascota se dibuja el contador de experiencia.
	public class LockheedAttack : GlobalProjectile
	{
		// --- Deteccion ---
		private const float DetectRange = 25f * 16f;      // a que distancia detecta enemigos
		private const float DisengageRange = 32f * 16f;   // si el enemigo se aleja mas, lo deja
		private const int MaxEngagedTicks = 10 * 60;      // como mucho 10 s persiguiendo al mismo

		// Lo lejos que puede irse del jugador. Tiene que quedarse por debajo de los 700 px
		// a los que LockheedPet lo teletransporta de vuelta (su punto de reposo esta unos
		// 64 px del jugador), si no, el teletransporte le interrumpiria el ataque.
		private const float LeashPixels = 36f * 16f;

		// Solo ataca a enemigos que esten a esta distancia del jugador como mucho (el
		// dragon se queda ademas a 3 bloques del enemigo, de ahi el margen con el limite).
		private const float TargetMaxFromOwner = 30f * 16f;

		//Posicion de ataque
		private const float AttackDistance = 3f * 16f;    // 3 bloques de distancia del borde del enemigo
		private const float FireMargin = 40f;             // tolerancia para empezar a escupir
		private const float ChaseSpeed = 12f;             // velocidad maxima de vuelo

		// Llamarada
		// Dano base de cada llama en el nivel 1 (se escala con el dano de invocacion del
		// jugador y con el nivel de Lockheed). Vive en LockheedStats para que el nivel
		// maximo se calcule a partir del mismo numero.
		private const int BaseDamage = LockheedStats.BaseFlameDamage;
		private const float Knockback = 1.5f;
		private const int FlameInterval = 3;              // una llama cada 3 ticks
		private const int BreathDuration = LockheedStats.FlamesPerAttack * FlameInterval; // 10 llamas = 0,5 s
		private const int BreathCooldown = 120;           // 2 s entre llamaradas
		private const float FlameSpeed = 11f;

		public override bool InstancePerEntity => true;

		private int targetIndex = -1;    // -1 = sin objetivo (la mascota va a lo suyo)
		private int engagedTicks;
		private int breathTimer;
		private int cooldown;
		private Vector2 chaseVelocity;

		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
		{
			return lateInstantiation && entity.type == ModContent.ProjectileType<LockheedPet>();
		}

		public override void PostAI(Projectile projectile)
		{
			// Solo el dueno de la mascota decide y la mueve; las llamas que crea se
			// sincronizan con el resto de jugadores.
			if (projectile.owner != Main.myPlayer)
				return;

			Player owner = Main.player[projectile.owner];
			if (!owner.active || owner.dead)
			{
				EndEngagement(0);
				return;
			}

			if (cooldown > 0)
				cooldown--;

			//Sin objetivo: buscar uno
			if (targetIndex < 0)
			{
				if (cooldown > 0)
					return;

				NPC found = FindTarget(projectile, owner);
				if (found == null)
					return;

				targetIndex = found.whoAmI;
				engagedTicks = 0;
				breathTimer = 0;
				chaseVelocity = projectile.velocity;
			}

			NPC target = Main.npc[targetIndex];
			engagedTicks++;

			//Comprobar que seguimos en combate 
			bool tooFarFromOwner = Vector2.Distance(projectile.Center, owner.Center) > LeashPixels;
			if (tooFarFromOwner || engagedTicks > MaxEngagedTicks)
			{
				EndEngagement(120);
				return;
			}

			bool targetGone = !target.CanBeChasedBy(projectile)
				|| Vector2.Distance(projectile.Center, target.Center) > DisengageRange;

			if (targetGone)
			{
				// Si hay otro enemigo cerca, pasa a por el; si no, vuelve con el jugador.
				NPC next = FindTarget(projectile, owner);
				if (next == null)
				{
					EndEngagement(30);
					return;
				}

				targetIndex = next.whoAmI;
				target = next;
				breathTimer = 0;
			}

			//Moverse, mirar y avisar a los demas jugadores
			MoveToward(projectile, target);
			FaceTarget(projectile, target);

			if (engagedTicks % 4 == 0)
				projectile.netUpdate = true;

			//Atacar
			float distance = Vector2.Distance(projectile.Center, target.Center);
			float fireDistance = AttackDistance + Math.Max(target.width, target.height) / 2f + FireMargin;
			bool lineOfSight = Collision.CanHitLine(projectile.position, projectile.width, projectile.height, target.position, target.width, target.height);

			if (breathTimer > 0)
			{
				breathTimer--;

				// Si se interpone un bloque, se corta la llamarada.
				if (!lineOfSight)
				{
					breathTimer = 0;
					cooldown = 30;
					return;
				}

				if (breathTimer % FlameInterval == 0)
					SpawnFlame(projectile, owner, target, playSound: breathTimer % (FlameInterval * 2) == 0);

				if (breathTimer == 0)
					cooldown = BreathCooldown;
			}
			else if (cooldown <= 0 && distance <= fireDistance && lineOfSight)
			{
				breathTimer = BreathDuration;
			}
		}

		private void EndEngagement(int newCooldown)
		{
			targetIndex = -1;
			engagedTicks = 0;
			breathTimer = 0;
			cooldown = newCooldown;
		}

		// Enemigo mas cercano dentro del alcance y sin bloques por medio.
		private static NPC FindTarget(Projectile pet, Player owner)
		{
			NPC best = null;
			float bestDistance = DetectRange;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.CanBeChasedBy(pet))
					continue;

				float distance = Vector2.Distance(pet.Center, npc.Center);
				if (distance >= bestDistance)
					continue;

				// No se aleja demasiado del jugador para ir a por un enemigo.
				if (Vector2.Distance(owner.Center, npc.Center) > TargetMaxFromOwner)
					continue;

				if (!Collision.CanHitLine(pet.position, pet.width, pet.height, npc.position, npc.width, npc.height))
					continue;

				best = npc;
				bestDistance = distance;
			}

			return best;
		}

		// Vuela hacia un punto situado a 3 bloques del borde del enemigo, del lado por el
		// que viene la mascota, y se queda ahi flotando (siguiendolo si se mueve).
		private void MoveToward(Projectile pet, NPC target)
		{
			Vector2 away = (pet.Center - target.Center).SafeNormalize(Vector2.UnitX);
			float desiredDistance = AttackDistance + Math.Max(target.width, target.height) / 2f;
			Vector2 desired = target.Center + away * desiredDistance;

			Vector2 toDesired = desired - pet.Center;
			float distance = toDesired.Length();

			if (distance > 6f)
			{
				// Frena de forma suave al llegar.
				float speed = MathHelper.Min(distance * 0.12f, ChaseSpeed);
				Vector2 wanted = toDesired / distance * speed;
				chaseVelocity = Vector2.Lerp(chaseVelocity, wanted, 0.18f);
			}
			else
			{
				chaseVelocity *= 0.8f;
			}

			// Se asigna directamente para que la IA normal de la mascota (que tiende a
			// volver con el jugador) no le gane mientras ataca.
			pet.velocity = chaseVelocity;
		}

		// El sprite original mira a la derecha: se voltea cuando el enemigo queda a la
		// izquierda, y se inclina un poco hacia arriba o abajo para apuntarle.
		private static void FaceTarget(Projectile pet, NPC target)
		{
			Vector2 toTarget = target.Center - pet.Center;

			// Margen para que no parpadee de lado cuando el enemigo esta justo encima o debajo.
			if (Math.Abs(toTarget.X) > 8f)
				pet.spriteDirection = toTarget.X < 0f ? -1 : 1;

			pet.direction = pet.spriteDirection;

			float angle = toTarget.ToRotation();
			if (pet.spriteDirection == -1)
				angle += MathHelper.Pi;

			angle = MathHelper.Clamp(MathHelper.WrapAngle(angle), -0.55f, 0.55f);
			pet.rotation = pet.rotation.AngleLerp(angle, 0.2f);
		}

		private static void SpawnFlame(Projectile pet, Player owner, NPC target, bool playSound)
		{
			Vector2 direction = (target.Center - pet.Center).SafeNormalize(Vector2.UnitX);

			// La llama sale un poco por delante de la mascota, con una pequena dispersion.
			Vector2 spawn = pet.Center + direction * 16f;
			Vector2 velocity = direction.RotatedByRandom(0.08f) * FlameSpeed;

			// Dano = dano base x dano de invocacion del jugador x multiplicador del nivel de Lockheed.
			LockheedPlayer lockheed = owner.GetModPlayer<LockheedPlayer>();
			float baseDamage = owner.GetTotalDamage(DamageClass.Summon).ApplyTo(BaseDamage);
			int damage = (int)(baseDamage * LockheedStats.DamageMultiplier(lockheed.Level));

			Projectile.NewProjectile(
				pet.GetSource_FromThis(),
				spawn,
				velocity,
				ModContent.ProjectileType<LockheedFlame>(),
				damage,
				Knockback,
				pet.owner);

			if (playSound)
				SoundEngine.PlaySound(SoundID.Item34 with { Volume = 0.5f }, pet.Center);
		}

		// Contador de experiencia encima de Lockheed: aparece cuando mata a un enemigo
		// ("3/20"), sube un poquito y se desvanece a los 2 segundos.
		public override void PostDraw(Projectile projectile, Color lightColor)
		{
			// Solo lo ve el dueno de la mascota.
			if (projectile.owner != Main.myPlayer)
				return;

			LockheedPlayer lockheed = Main.player[projectile.owner].GetModPlayer<LockheedPlayer>();
			if (lockheed.counterTimer <= 0)
				return;

			string text;
			Color color;

			if (lockheed.CounterIsLevelUp)
			{
				text = Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedLevelUp", lockheed.Level);
				color = new Color(255, 225, 120);
			}
			else if (lockheed.IsMaxLevel)
			{
				text = Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedMaxLevel");
				color = new Color(255, 225, 120);
			}
			else if (lockheed.CappedByProgression)
			{
				text = LockheedStats.CapHint(LockheedStats.CurrentMaxLevel);
				color = new Color(255, 150, 60);
			}
			else
			{
				text = $"{lockheed.XpInLevel}/{lockheed.XpNeededForNextLevel}";
				color = Color.White;
			}

			float elapsed = LockheedPlayer.CounterDisplayTicks - lockheed.counterTimer;
			float alpha = MathHelper.Clamp(lockheed.counterTimer / 30f, 0f, 1f); // se desvanece en el ultimo medio segundo
			Vector2 position = projectile.Top - Main.screenPosition + new Vector2(0f, -10f - elapsed * 0.08f);

			Utils.DrawBorderString(Main.spriteBatch, text, position, color * alpha, 0.9f, 0.5f, 1f);
		}
	}
}