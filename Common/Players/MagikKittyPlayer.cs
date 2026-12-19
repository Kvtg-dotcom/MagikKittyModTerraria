using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Projectiles;
using MagikKittyMod.Content.Items.Armor.Kitty;
using Terraria.Audio;
using Terraria.Localization;

namespace MagikKittyMod.Common.Players
{
	public class MagikKittyPlayer : ModPlayer
	{
		// ---------------- Magik ----------------
		public bool magikAccessoryEquipped;
		public bool magikArmed;
		public int magikCooldown;
		public const int MagikCooldownMax = 60 * 60;

		// Ticks de "inmunidad" tras usar un portal de Magik: evita que, al
		// aparecer justo al lado del portal gemelo, este se active de
		// inmediato y te devuelva al sitio de partida sin que te des cuenta.
		public int magikPortalImmunity;

		// "Discos de paso": dash con portales (tecla propia, cooldown aparte del portal principal).
		public int magikDashCooldown;
		public const int MagikDashCooldownMax = 5 * 60;
		private const float MagikDashDistance = 10f * 16f; // 10 bloques
		private const float MagikDashStep = 8f;

		// True mientras está abierto el menú de "elige un bioma" que aparece
		// al entrar en el portal del Inframundo. Se pone a false en cuanto
		// eliges un bioma (MagikHellPortal.cs) o si te alejas del portal sin
		// elegir nada (también en MagikHellPortal.cs).
		public bool magikBiomeMenuOpen;

		// ---------------- Kitty ----------------
		public bool kittyAccessoryEquipped;
		public bool kittyPhasing;
        public int kittyPhaseTimer;
		public const int KittyPhaseDuration = 7 * 60;
		private const int KittyPhaseConfuseTime = 3 * 60; // desorientados
		private const int KittyPhaseBurnTime = 2 * 60;    // fuego sombrio (dano en el tiempo)
		public int kittyCooldown;
		// Cooldown minimo si cancelas la habilidad (para que no se pueda spamear).
		public const int KittyMinCooldown = 3 * 60;
		
		// Opacidad actual del personaje: 1 = normal, menos = semitransparente.
		private float kittyAlpha = 1f;
		public const int KittyCooldownMax = 30 * 60;

		// Velocidad vertical "propia" que usamos mientras dura la fase, para simular
		// gravedad y salto sin depender del motor de colisiones de Terraria.
		private float phaseVerticalVelocity;

		// True si, al final del último tick, el jugador estaba de pie sobre la
		// superficie de arriba de algún bloque (necesario para poder saltar).
		private bool phaseGrounded;

		// Posición a la que debe quedar el jugador al final del tick actual.
		// La calculamos en PreUpdate y la aplicamos en PostUpdate, para que el
		// motor de movimiento normal de Terraria (que corre justo después de
		// PreUpdate) no vuelva a mover al jugador por su cuenta con la misma
		// velocidad y duplique el desplazamiento.
		private Vector2 phaseTargetPosition;

		// True solo durante el tick en el que de verdad se ha calculado
		// "phaseTargetPosition". Sin esto, si PostUpdate se ejecuta en un tick
		// en el que todavía no se ha calculado nada (el primer tick justo al
		// activar la habilidad), se usaría el valor por defecto (0,0) y
		// aparecerías teletransportado a la esquina del mapa.
        private bool phaseMoveComputedThisTick;

		// ---- Posición en red para las COPIAS remotas de este jugador ----
		// El paquete de sincronización propio del mod (SendClientChanges más
		// abajo) manda, además de kittyPhasing/kittyPhaseTimer, la posición
		// exacta del jugador que usa la habilidad. En las demás copias del
		// jugador (las que ven los otros clientes) NO recalculamos el
		// movimiento localmente — los controles (izquierda/derecha/salto) que
		// llegan sincronizados para un jugador remoto vienen del paquete
		// normal de Terraria, que nosotros mismos ponemos a "false" al final
		// de ApplyPhasingMovement antes de que se envíe, así que siempre
		// llegarían como "sin pulsar nada". Por eso, en vez de simular mal el
		// movimiento con esos controles, aplicamos directamente la posición
		// que nos llega por red: es lo único fiable para que se vea fluido.
		private Vector2 networkedPhasePosition;
		private bool hasNetworkedPhasePosition;

		public override void ResetEffects()
		{
			magikAccessoryEquipped = false;
			kittyAccessoryEquipped = false;

			// Mientras dura la fase de Kitty, es inmune a cualquier debuff
			// (veneno, maldición, el "En llamas" de la lava, etc.): si algo
			// consigue aplicárselo, se le quita en el mismo tick. ResetEffects
			// se llama una vez por tick, así que esto se comprueba siempre.
			if (kittyPhasing)
			{
				for (int i = 0; i < Player.buffType.Length; i++)
				{
					if (Player.buffType[i] > 0 && Main.debuff[Player.buffType[i]])
					{
						Player.DelBuff(i);
						i--;
					}
				}
			}
		}
		private void TryMagikDash(TriggersSet triggersSet)
		{

			if (!magikAccessoryEquipped)
         	{
        		return;
    		}

			if (magikDashCooldown > 0)
			{
				int secondsLeft = magikDashCooldown / 60 + 1;
				Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalOnCooldown", secondsLeft), 255, 90, 90);
				return;
			}

			if (Player.dead || Player.CCed)
				return;

			// Direccion segun W/A/S/D y sus combinaciones. Sin ninguna, hacia donde mira.
			Vector2 dir = Vector2.Zero;
			if (triggersSet.Left) dir.X -= 1f;
			if (triggersSet.Right) dir.X += 1f;
			if (triggersSet.Up) dir.Y -= 1f;
			if (triggersSet.Down) dir.Y += 1f;
			if (dir == Vector2.Zero)
				dir.X = Player.direction;
			dir.Normalize(); // en diagonal tambien son 10 bloques

			// Avanza en pasos cortos hasta 10 bloques y se detiene antes de una pared,
			// de la lava o del borde del mundo. Si el destino queda dentro de un bloque,
			// prueba a subirlo 1 y luego 2 bloques (escalones), para subir salientes.
			const float MaxStepUp = 2f * 16f;
			bool canStepUp = dir.X != 0f; // solo en dashes con componente horizontal

			Vector2 start = Player.position;
			Vector2 best = start;

			for (float d = MagikDashStep; d <= MagikDashDistance; d += MagikDashStep)
			{
				Vector2 baseCandidate = start + dir * d;
				Vector2? found = null;

				for (float lift = 0f; lift <= MaxStepUp; lift += 16f)
				{
				Vector2 candidate = baseCandidate - new Vector2(0f, lift);

				if (candidate.X < 48f || candidate.Y < 48f ||
					candidate.X > (Main.maxTilesX - 3) * 16f - Player.width ||
					candidate.Y > (Main.maxTilesY - 3) * 16f - Player.height)
					break;

				// Con la fase de Kitty activa se puede atravesar bloques.
				if (kittyPhasing || !Collision.SolidCollision(candidate, Player.width, Player.height))
				{
					found = candidate;
					break;
				}

				if (!canStepUp)
					break;
			}

			// Pared demasiado alta (mas de 2 bloques): el dash se detiene aqui.
				if (!found.HasValue)
					break;

				if (Collision.LavaCollision(found.Value, Player.width, Player.height))
					break;

				best = found.Value;
			}

			if (Vector2.Distance(start, best) < 24f)
			{
				Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.DashPathBlocked"), 255, 180, 60);
				return;
			}

			Vector2 originCenter = Player.Center;

			Player.position = best;
			Player.oldPosition = Player.position;
			Player.velocity = dir * 4f;
			Player.fallStart = (int)(Player.position.Y / 16f); // sin dano de caida tras el dash
			Player.immune = true;
			Player.immuneTime = System.Math.Max(Player.immuneTime, 20); // inmunidad breve, borra estas dos lineas si no la quieres

			// Un portal donde estabas y otro donde apareces; cada uno dura 2 segundos.
			int portalType = ModContent.ProjectileType<MagikDashPortal>();

			var source = Player.GetSource_Misc("MagikKittyMod:MagikDash");
			Projectile.NewProjectile(source, originCenter, Vector2.Zero, portalType, 0, 0f, Player.whoAmI);
			Projectile.NewProjectile(source, Player.Center, Vector2.Zero, portalType, 0, 0f, Player.whoAmI);

			SoundEngine.PlaySound(SoundID.Item8, originCenter);
			SoundEngine.PlaySound(SoundID.Item8, Player.Center);

			magikDashCooldown = MagikDashCooldownMax;
		}
		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			// Dash de Magik
			if (MagikKittyMod.MagikDashKeybind.JustPressed)
				TryMagikDash(triggersSet);
			
			// --- Magik: armar el portal ---
			if (MagikKittyMod.MagikPortalKeybind.JustPressed)
			{
				if (!magikAccessoryEquipped)
    			{
    				return;
   				}

			    if (magikCooldown > 0)
				{
					int secondsLeft = magikCooldown / 60 + 1;
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalOnCooldown", secondsLeft), 255, 90, 90);
				}
				else if (Player.ZoneUnderworldHeight && !magikArmed)
				{
					// En el Inframundo no hace falta elegir un punto con el clic: el portal que
					// lleva a un bioma de la superficie aparece directamente delante del jugador.
					MagikPortalHelper.OpenSurfacePortal(Player);
					magikCooldown = MagikCooldownMax;
				}
				else if (!magikArmed)
				{
					magikArmed = true;
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalChoosePoint"), 150, 100, 255);
				}
				else
				{
					magikArmed = false;
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.PortalCancelled"), 200, 200, 200);
				}
			}
			
			if (magikArmed && Main.mouseLeft && Main.mouseLeftRelease && !Main.mouseText)
			{
				magikArmed = false;
				Player.mouseInterface = true;
				Player.controlUseItem = false;
				Vector2 target = Main.MouseWorld;
				MagikPortalHelper.OpenPortalPair(Player, target);
				magikCooldown = MagikCooldownMax;
			}

			// --- Magik: elegir bioma en el portal del Inframundo ---
			if (magikBiomeMenuOpen)
			{
				ModKeybind[] biomeKeybinds = MagikKittyMod.MagikBiomeKeybinds;
				for (int i = 0; i < biomeKeybinds.Length; i++)
				{
					if (biomeKeybinds[i].JustPressed)
					{
						magikBiomeMenuOpen = false;
						MagikPortalHelper.TeleportToBiome(Player, i + 1);
						break;
					}
				}
			}

			// --- Kitty: activar intangibilidad / atravesar paredes ---
			if (MagikKittyMod.KittyPhaseKeybind.JustPressed)
			{
				if (!magikAccessoryEquipped)
    			{
      				return;
    			}

				if (kittyPhasing)
				{
					// Pulsar la tecla otra vez cancela la habilidad.
					EndPhasing(canceled: true);
				}
				else if (kittyCooldown > 0)
				{
					int secondsLeft = kittyCooldown / 60 + 1;
					Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.KittyPhaseOnCooldown", secondsLeft), 255, 90, 90);
				}
				else
				{
					kittyPhasing = true;
					kittyPhaseTimer = KittyPhaseDuration;
					phaseVerticalVelocity = 0f;
					phaseGrounded = false;
				}
			}
		}

		private const int PrinceCapeID = 5080; // Capa del Príncipe
		private const int RedAndSilverDyeID = 1051; // Tinte Rojo y Plateado
		private bool kittyCapePlaced;

		public override void PreUpdate()
		{
			phaseMoveComputedThisTick = false;

			// Se vuelve semitransparente al activar y recupera la opacidad al terminar.
			float targetAlpha = kittyPhasing ? 0.45f : 1f;
			kittyAlpha = MathHelper.Lerp(kittyAlpha, targetAlpha, 0.2f);
			if (System.Math.Abs(kittyAlpha - targetAlpha) < 0.01f)
				kittyAlpha = targetAlpha;

			if (magikCooldown > 0)
				magikCooldown--;

			if (magikDashCooldown > 0)
				magikDashCooldown--;

			if (kittyCooldown > 0)
				kittyCooldown--;

			if (magikPortalImmunity > 0)
				magikPortalImmunity--;

			if (magikArmed && !magikAccessoryEquipped)
				magikArmed = false;

			UpdateKittyCape();

			if (kittyPhasing)
			{
				// Solo el dueño de la habilidad simula su propio movimiento
				// (colisión, gravedad, salto). Las copias de este jugador en
				// las pantallas de los demás NO recalculan nada aquí: su
				// posición la fija directamente PostUpdate a partir de lo que
				// llega por red (ver networkedPhasePosition más arriba).
				if (Player.whoAmI == Main.myPlayer)
				{
					if (!kittyAccessoryEquipped)
					{
						EndPhasing();
						return;
					}

					kittyPhaseTimer--;
					if (kittyPhaseTimer <= 0)
					{
						EndPhasing();
						return;
					}

					ApplyPhasingMovement();
				}
				else
				{
					// Evita que la gravedad/colisión normal de Terraria
					// empuje a esta copia remota mientras esperamos a que
					// PostUpdate le imponga la posición real recibida por red.
					Player.gravity = 0f;
					Player.maxFallSpeed = 0f;
				}
			}
		}

		// Se ejecuta al final del tick, después de que el motor de movimiento
		// normal de Terraria haya terminado de procesar al jugador. Forzamos
		// aquí la posición final para que el desplazamiento de este tick sea
		// EXACTAMENTE el que calculamos en ApplyPhasingMovement, y no se
		// duplique con lo que Terraria haya hecho por su cuenta mientras tanto.
		public override void PostUpdate()
		{
			if (!kittyPhasing)
				return;

			if (Player.whoAmI == Main.myPlayer)
			{
				if (phaseMoveComputedThisTick)
					Player.position = phaseTargetPosition;
				
				ApplyPhaseEffectToEnemies();
			}
			else if (hasNetworkedPhasePosition)
			{
				// Última posición real recibida del dueño de la habilidad.
				// Se aplica AQUÍ, al final del todo, para que gane siempre
				// a cualquier física normal que Terraria le haya aplicado a
				// esta copia remota durante este mismo tick.
				Player.position = networkedPhasePosition;
			}
		}
		// Efecto de Kitty sobre los enemigos: al atravesarlos durante la fase los desorienta
		// (Confundido) y les prende fuego sombrio (dano en el tiempo).
		private void ApplyPhaseEffectToEnemies()
		{
			// Un poco mas grande que el jugador para que el contacto sea tolerante.
			Rectangle area = Player.Hitbox;
			area.Inflate(6, 6);

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				// Solo enemigos "de verdad": ignora NPC amistosos, criaturas e invulnerables.
				if (!npc.active || !npc.CanBeChasedBy())
					continue;

				if (!area.Intersects(npc.Hitbox))
					continue;

				// Si ya esta desorientado no se repite: asi el efecto no se refresca cada tick.
				if (npc.HasBuff(BuffID.Confused))
					continue;

				npc.AddBuff(BuffID.Confused, KittyPhaseConfuseTime);
				npc.AddBuff(BuffID.ShadowFlame, KittyPhaseBurnTime);

				// Particulas solo si el efecto ha entrado (los jefes suelen ser inmunes).
				if (npc.HasBuff(BuffID.Confused))
				{
					for (int d = 0; d < 10; d++)
					{
						int dust = Dust.NewDust(npc.position, npc.width, npc.height, DustID.PurpleTorch, 0f, 0f, 120, default, 1.4f);
						Main.dust[dust].noGravity = true;
						Main.dust[dust].velocity *= 1.5f;
					}
				}
			}
		}
		// Llamado desde MagikKittyMod.HandlePacket cuando llega la posición
		// en red de OTRO jugador que está usando la habilidad de Kitty.
		// También calculamos una velocidad aproximada (para que la animación
		// de correr/caer no se vea congelada) a partir del desplazamiento
		// entre la última posición recibida y esta.
		public void ReceiveNetworkPhasePosition(Vector2 position)
		{
			if (hasNetworkedPhasePosition)
				Player.velocity = position - networkedPhasePosition;

			networkedPhasePosition = position;
			hasNetworkedPhasePosition = true;
		}

		// ---------------- Sincronización multijugador ----------------
		// kittyPhasing/kittyPhaseTimer hay que sincronizarlos a mano: son
		// campos añadidos por el mod, y tModLoader solo sincroniza por su
		// cuenta los campos "de serie" de Player (posición, vida, buffs...).
		// Sin esto, en otros clientes tu personaje se quedaría chocando con
		// las paredes en vez de atravesarlas, porque en su simulación local
		// nunca se activaría ApplyPhasingMovement().
		public override void CopyClientState(ModPlayer targetCopy)
		{
			var clone = (MagikKittyPlayer)targetCopy;
			clone.kittyPhasing = kittyPhasing;
			clone.kittyPhaseTimer = kittyPhaseTimer;
		}

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			var clone = (MagikKittyPlayer)clientPlayer;
			if (clone.kittyPhasing == kittyPhasing && clone.kittyPhaseTimer == kittyPhaseTimer)
				return;

			ModPacket packet = Mod.GetPacket();
			packet.Write(MagikKittyMod.MessageType_KittyPhaseSync);
			packet.Write((byte)Player.whoAmI);
			packet.Write(kittyPhasing);
			packet.Write(kittyPhaseTimer);
			// Se manda la posición ya calculada de este tick (PostUpdate ya
			// se ejecutó antes de que el juego llame a SendClientChanges),
			// así los demás clientes reciben la posición real cuadro a
			// cuadro en vez de esperar al paquete de posición normal de
			// Terraria (que va más lento y, para este movimiento, no sirve).
			packet.WriteVector2(Player.position);
			packet.Send();
		}

		// Esto hace que al ponerse la ropa de kitty, se te ponga automaticamente una capa.
		private void UpdateKittyCape()
		{
			int kittyBodyType = ModContent.ItemType<KittyBody>();
			bool wearingKittyBody = Player.armor[11].type == kittyBodyType;

			if (wearingKittyBody)
			{
				// Acabas de ponerte la chaqueta (o es la primera comprobación
				// con ella puesta): coloca la capa y el tinte UNA sola vez.
				// Mientras sigas llevándola puesta no se vuelve a tocar nada,
				// así que si sacas la capa a mano no aparece otra en su lugar.
				if (!kittyCapePlaced)
				{
					if (Player.armor[13].IsAir)
						Player.armor[13] = new Item(PrinceCapeID);

					if (Player.dye[3].IsAir)
						Player.dye[3] = new Item(RedAndSilverDyeID);

					kittyCapePlaced = true;
				}
			}
			else if (kittyCapePlaced)
			{
				// Te has quitado la chaqueta: si la capa/tinte siguen siendo
				// los que colocamos nosotros, los retiramos también.
				if (Player.armor[13].type == PrinceCapeID)
					Player.armor[13] = new Item();

				if (Player.dye[3].type == RedAndSilverDyeID)
					Player.dye[3] = new Item();

				kittyCapePlaced = false;
			}
		}

		private void EndPhasing(bool canceled = false)
		{
			// Fraccion de la habilidad que se ha usado (0 = nada, 1 = todo).
			float usedFraction = MathHelper.Clamp(1f - kittyPhaseTimer / (float)KittyPhaseDuration, 0f, 1f);

			kittyPhasing = false;
			hasNetworkedPhasePosition = false;

			if (canceled)
			{
				// Si cancelas, solo pagas el cooldown de lo que has usado (con un minimo).
				kittyCooldown = System.Math.Max(KittyMinCooldown, (int)(KittyCooldownMax * usedFraction));
			}
			else
			{
				// Se agoto el tiempo o te quitaste el accesorio: cooldown completo.
				kittyCooldown = KittyCooldownMax;
			}
		}

		// Movimiento de Kitty durante la fase: se mueve libremente en horizontal
		// y atraviesa cualquier bloque en vertical, EXCEPTO que, al caer, se
		// queda de pie sobre la primera superficie que pisa por arriba —
		// exactamente como una plataforma normal de Terraria. Si mantienes
		// pulsado "abajo", te dejas caer a través de esa superficie.
		private void ApplyPhasingMovement()
		{
			const float phaseSpeed = 6f;
			const float gravity = 0.4f;
			const float maxFallSpeed = 10f;
			const float jumpSpeed = 6.5f;

			float moveX = 0f;
			if (Player.controlLeft) moveX -= 1f;
			if (Player.controlRight) moveX += 1f;

			// Solo se puede saltar si al final del tick anterior estábamos
			// apoyados sobre un bloque (si no, sería salto infinito en el aire).
			if (Player.controlJump && phaseGrounded)
			{
				phaseVerticalVelocity = -jumpSpeed;
				phaseGrounded = false;
			}

			phaseVerticalVelocity += gravity;
			if (phaseVerticalVelocity > maxFallSpeed)
				phaseVerticalVelocity = maxFallSpeed;

			Vector2 position = Player.position;
			position.X += moveX * phaseSpeed;

			phaseGrounded = false;

			// Solo comprobamos colisión cuando caemos (o estamos quietos) y no
			// mantenemos pulsado "abajo" (para poder atravesar el bloque adrede).
			if (phaseVerticalVelocity >= 0f && !Player.controlDown)
			{
				float feetY = position.Y + Player.height;

				int tileXLeft = (int)(position.X / 16f);
				int tileXRight = (int)((position.X + Player.width) / 16f);
				int tileY = (int)((feetY + phaseVerticalVelocity) / 16f);

				if (tileY >= 0 && tileY < Main.maxTilesY)
				{
					for (int x = tileXLeft; x <= tileXRight; x++)
					{
						if (x < 0 || x >= Main.maxTilesX)
							continue;

						Tile tile = Main.tile[x, tileY];
						if (!tile.HasTile)
							continue;

						float tileTop = tileY * 16f;

						// Solo cuenta como "suelo" si veníamos de encima de esa
						// baldosa; si no, no podríamos atravesar bloques por el
						// lateral o por debajo mientras saltamos.
						if (feetY <= tileTop + 1f)
						{
							position.Y = tileTop - Player.height;
							phaseVerticalVelocity = 0f;
							phaseGrounded = true;
							break;
						}
					}
				}
			}

			if (!phaseGrounded)
				position.Y += phaseVerticalVelocity;

			Vector2 delta = position - Player.position;
			phaseTargetPosition = position;
			phaseMoveComputedThisTick = true;

			// La animación de caminar/caer de Terraria lee esta velocidad, así
			// que la igualamos al desplazamiento real de este tick.
			Player.velocity = delta;


			if (Main.rand.NextBool(3))
				Dust.NewDust(Player.position, Player.width, Player.height, DustID.PurpleTorch, 0f, 0f, 150, default, 1.2f);

			Player.controlLeft = false;
			Player.controlRight = false;
			Player.controlUp = false;
			Player.controlDown = false;
			Player.controlJump = false;
			Player.gravity = 0f;
			Player.maxFallSpeed = 0f;
			Player.fallStart = (int)(position.Y / 16f);
		}


		public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
		{
			return kittyPhasing;
		}

		public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
		{
			if (kittyAlpha < 1f)
			{
				r *= kittyAlpha;
				g *= kittyAlpha;
				b *= kittyAlpha;
				a *= kittyAlpha;
			}
		}
	}
}