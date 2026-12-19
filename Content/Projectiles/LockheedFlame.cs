using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;

namespace MagikKittyMod.Content.Projectiles
{
	// Llama que escupe Lockheed. No tiene sprite propio: se dibuja con particulas
	// de fuego (como el lanzallamas) y usa una textura vanilla solo para poder
	// cargarse. Se detiene al chocar con bloques y prende fuego a los enemigos.
	public class LockheedFlame : ModProjectile
	{
		public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Flames;

		public override void SetDefaults()
		{
			Projectile.width = 28;
			Projectile.height = 28;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Summon;
			Projectile.penetrate = -1;

			// Velocidad (11) x vida (16 ticks) = unos 11 bloques de alcance. Lockheed se
			// acerca a unos 3 bloques del enemigo, asi que no necesita mas.
			Projectile.timeLeft = 16;

			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.alpha = 255;

			// Cada llama golpea una sola vez a cada enemigo.
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 40;
		}

		public override void AI()
		{
			// Particulas de fuego: la propia llama es lo que se ve.
			for (int i = 0; i < 2; i++)
			{
				int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0f, 0f, 100, default, Main.rand.NextFloat(1.4f, 2.2f));
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity = Projectile.velocity * 0.25f + Main.rand.NextVector2Circular(1f, 1f);
			}

			// Humo al final de su recorrido.
			if (Projectile.timeLeft < 6 && Main.rand.NextBool(3))
			{
				int s = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Smoke, 0f, 0f, 150, default, 1.2f);
				Main.dust[s].noGravity = true;
				Main.dust[s].velocity *= 0.4f;
			}

			Lighting.AddLight(Projectile.Center, 1f, 0.55f, 0.15f);

			// Prende fuego a los enemigos que toca (solo si todavia no estan ardiendo,
			// para no mandar la orden cada tick) y los apunta en la experiencia de
			// Lockheed: si mueren ardiendo poco despues, la muerte cuenta.
			if (Projectile.owner == Main.myPlayer)
			{
				LockheedPlayer lockheed = Main.player[Projectile.owner].GetModPlayer<LockheedPlayer>();

				for (int i = 0; i < Main.maxNPCs; i++)
				{
					NPC npc = Main.npc[i];
					if (!npc.CanBeChasedBy(Projectile))
						continue;

					if (!Projectile.Hitbox.Intersects(npc.Hitbox))
						continue;

					lockheed.NoteFlameContact(npc);

					if (!npc.HasBuff(BuffID.OnFire))
						npc.AddBuff(BuffID.OnFire, 180);
				}
			}
		}

		// Si esta llama remata al enemigo, cuenta como una muerte de Lockheed (experiencia).
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Projectile.owner != Main.myPlayer || target.life > 0)
				return;

			// Ignora criaturas y NPC amistosos.
			if (target.friendly || target.townNPC || target.lifeMax <= 5)
				return;

			LockheedPlayer lockheed = Main.player[Projectile.owner].GetModPlayer<LockheedPlayer>();
			lockheed.AddKill();

			// Ya esta contada: que no se vuelva a contar como muerte por quemaduras.
			lockheed.ForgetNpc(target.whoAmI);
		}

		// El dibujo lo hacen las particulas, asi que no se pinta el sprite.
		public override bool PreDraw(ref Color lightColor)
		{
			return false;
		}
	}
}