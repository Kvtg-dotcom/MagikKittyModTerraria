using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace MagikKittyMod.Common.Players
{
	// Experiencia de Lockheed. Se guarda con el personaje: cada vez que Lockheed mata a
	// un enemigo se suma una muerte. Subir de nivel pide cada vez 2 muertes mas que el
	// nivel anterior (20, 22, 24...) y cada nivel da un 15% mas de dano.

	// Cuenta dos tipos de muerte:
	//  - Directa: una llama de Lockheed remata al enemigo (lo avisa LockheedFlame).
	//  - Por quemaduras: el enemigo muere ardiendo poco despues de que una llama lo toque.
	public class LockheedPlayer : ModPlayer
	{
		// El contador "3/22" encima de Lockheed se ve 2 segundos.
		public const int CounterDisplayTicks = 2 * 60;

		// Una muerte por fuego cuenta para Lockheed si una llama toco al enemigo en los
		// ultimos 4 segundos (el fuego dura 3).
		private const int BurnCreditTicks = 4 * 60;

		// Muerte por quemaduras: el enemigo se muere cuando el fuego le quita los ultimos
		// puntos de vida (cada tic de fuego quita muy poco). Si le quedaba mas vida que
		// esto justo antes de morir, lo mato otra cosa (un golpe) y no cuenta.
		private const int MaxLifeForBurnKill = 15;

		// Enemigos que las llamas de Lockheed han tocado hace poco (por numero de NPC).
		private readonly Dictionary<int, BurnRecord> burning = new Dictionary<int, BurnRecord>();

		private struct BurnRecord
		{
			public int type;
			public uint lastContactTick;
			public int lastLife;
		}

		// Muertes acumuladas de Lockheed (de ahi salen el nivel y la experiencia).
		public int kills;

		// Ticks que le quedan al contador visible encima de Lockheed.
		public int counterTimer;

		// True si la ultima muerte ha hecho subir de nivel (se muestra "Nivel X" en vez del contador).
		public bool CounterIsLevelUp { get; private set; }

		// Se empieza en el nivel 1.
		// Nivel efectivo: el que dan las muertes, sin pasar del tope que permite el progreso del mundo.
		public int Level => Math.Min(LockheedStats.LevelFromKills(kills), LockheedStats.CurrentMaxLevel);

		// Nivel maximo absoluto (el de MaxLevel).
		public bool IsMaxLevel => Level >= LockheedStats.MaxLevel;

		// En el tope del progreso actual, pero podra seguir subiendo al avanzar en el juego.
		public bool CappedByProgression => Level >= LockheedStats.CurrentMaxLevel && !IsMaxLevel;

		// Muertes conseguidas dentro del nivel actual (0 si esta en un tope).
		public int XpInLevel => Level >= LockheedStats.CurrentMaxLevel ? 0 : kills - LockheedStats.KillsToReachLevel(Level);

		// Muertes que pide el nivel actual para pasar al siguiente (20, 22, 24...).
		public int XpNeededForNextLevel => LockheedStats.XpToNextLevel(Level);

		// Se llama cuando Lockheed mata a un enemigo.
		public void AddKill()
		{
			int oldLevel = Level;
			int cap = LockheedStats.CurrentMaxLevel;

			// Con el tope del momento alcanzado, ya no se acumula experiencia.
			if (kills < LockheedStats.KillsToReachLevel(cap))
				kills++;

			CounterIsLevelUp = Level > oldLevel;
			counterTimer = CounterDisplayTicks;

			// Aviso en el chat al llegar a un tope que se levanta avanzando en el juego.
			if (CounterIsLevelUp && Level >= cap && cap < LockheedStats.MaxLevel)
				Main.NewText(LockheedStats.CapMessage(cap), 255, 190, 80);
		}

		// Una llama de Lockheed ha tocado a este enemigo: se apunta para ver si despues
		// muere por las quemaduras.
		public void NoteFlameContact(NPC npc)
		{
			burning[npc.whoAmI] = new BurnRecord
			{
				type = npc.type,
				lastContactTick = Main.GameUpdateCount,
				lastLife = npc.life
			};
		}

		// Para que una muerte directa no se cuente dos veces.
		public void ForgetNpc(int npcIndex)
		{
			burning.Remove(npcIndex);
		}

		public override void PostUpdate()
		{
			if (counterTimer > 0)
				counterTimer--;

			CheckBurnKills();
		}

		// Revisa los enemigos que Lockheed estaba quemando: si uno ha muerto de las
		// quemaduras (no por un golpe ni porque desaparezca), suma la muerte.
		private void CheckBurnKills()
		{
			if (burning.Count == 0)
				return;

			foreach (int index in new List<int>(burning.Keys))
			{
				BurnRecord record = burning[index];
				NPC npc = Main.npc[index];
				bool sameNpc = npc.type == record.type;

				// Sigue vivo: se actualiza su vida y se olvida si hace tiempo que no lo toca una llama.
				if (npc.active && sameNpc && npc.life > 0)
				{
					if (Main.GameUpdateCount - record.lastContactTick > BurnCreditTicks)
					{
						burning.Remove(index);
					}
					else
					{
						record.lastLife = npc.life;
						burning[index] = record;
					}

					continue;
				}

				// Ya no esta: o ha muerto, o ha desaparecido (despawn) y su hueco se ha reutilizado.
				burning.Remove(index);

				bool died = !npc.active && npc.life <= 0 && sameNpc;
				bool recentContact = Main.GameUpdateCount - record.lastContactTick <= BurnCreditTicks;
				bool burnDeath = record.lastLife <= MaxLifeForBurnKill && npc.HasBuff(BuffID.OnFire);

				if (died && recentContact && burnDeath)
					AddKill();
			}
		}

		public override void SaveData(TagCompound tag)
		{
			tag["lockheedKills"] = kills;
		}

		public override void LoadData(TagCompound tag)
		{
			kills = Math.Clamp(tag.GetInt("lockheedKills"), 0, LockheedStats.MaxKills);
		}
	}
}