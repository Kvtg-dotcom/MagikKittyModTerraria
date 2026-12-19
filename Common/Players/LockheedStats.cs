using System;
using Terraria;
using Terraria.Localization;

namespace MagikKittyMod.Common.Players
{
	// Cifras del sistema de experiencia de Lockheed. Todo el calculo del nivel maximo
	// sale de aqui: si cambias el dano base o el numero de llamas por ataque, el nivel
	// maximo se recalcula solo.
	public static class LockheedStats
	{
		// Muertes necesarias para pasar del nivel 1 al 2. Cada nivel siguiente pide
		// XpIncreasePerLevel muertes mas que el anterior.
		public const int BaseXpPerLevel = 20;
		public const int XpIncreasePerLevel = 3;

		// Cada nivel hace un 15% mas de dano que el anterior (se acumula: nivel 3 = 1,15 x 1,15).
		public const double DamageGainPerLevel = 0.15;

		// Dano de cada llama en el nivel 1 (antes de aplicar el dano de invocacion del jugador).
		public const int BaseFlameDamage = 9;

		// Un "ataque" de Lockheed es una llamarada completa, formada por 10 llamas.
		public const int FlamesPerAttack = 10;

		// Nivel maximo: el primero en que Lockheed mata a Moon Lord en 25 ataques o menos.
		public static readonly int MaxLevel = 60;

		// Tope de nivel segun el progreso del mundo.
		public const int PreHardmodeMaxLevel = 13;   // antes del Hardmode
		public const int HardmodeMaxLevel = 30;      // en Hardmode, antes de vencer a Moon Lord

		// Nivel maximo permitido ahora mismo en este mundo (MaxLevel = 60 tras Moon Lord).
		public static int CurrentMaxLevel
		{
			get
			{
				if (NPC.downedMoonlord)
					return MaxLevel;

				if (Main.hardMode)
					return HardmodeMaxLevel;

				return PreHardmodeMaxLevel;
			}
		}

		// Aviso en el chat al llegar a un tope que se levanta avanzando en el juego.
		public static string CapMessage(int cap)
		{
			return cap == PreHardmodeMaxLevel
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedCapMessageHardmode", cap)
				: Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedCapMessageMoonLord", cap);
		}

		// Texto corto que sale encima de Lockheed cuando mata estando en el tope.
		public static string CapHint(int cap)
		{
			return cap == PreHardmodeMaxLevel
				? Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedCapHintHardmode")
				: Language.GetTextValue("Mods.MagikKittyMod.Messages.LockheedCapHintMoonLord");
		}

		// Muertes acumuladas necesarias para llegar al nivel maximo.
		public static int MaxKills => KillsToReachLevel(MaxLevel);

		// Muertes que hacen falta para pasar de "level" al siguiente (nivel 1 -> 20, nivel 2 -> 22...).
		public static int XpToNextLevel(int level)
		{
			return BaseXpPerLevel + XpIncreasePerLevel * (Math.Max(level, 1) - 1);
		}

		// Muertes acumuladas necesarias para ESTAR en "level" (nivel 1 -> 0, nivel 2 -> 20,
		// nivel 3 -> 42, nivel 4 -> 66...). Es la suma de los requisitos de los niveles anteriores.
		public static int KillsToReachLevel(int level)
		{
			int n = level - 1;
			if (n <= 0)
				return 0;

			return n * (2 * BaseXpPerLevel + (n - 1) * XpIncreasePerLevel) / 2;
		}

		// Nivel que corresponde a unas muertes acumuladas.
		public static int LevelFromKills(int kills)
		{
			int level = 1;
			while (level < MaxLevel && kills >= KillsToReachLevel(level + 1))
				level++;

			return level;
		}

		// Multiplicador de dano de un nivel (nivel 1 = x1).
		public static float DamageMultiplier(int level)
		{
			return (float)Math.Pow(1.0 + DamageGainPerLevel, Math.Max(level, 1) - 1);
		}
	}
}