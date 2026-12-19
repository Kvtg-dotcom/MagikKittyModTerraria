using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using MagikKittyMod.Content.Items.Pets;

namespace MagikKittyMod.Common.Systems
{
	// Añade a Lockheed (con un 10% de probabilidad) a los cofres de la
	// mazmorra ya generados en el mundo. Se ejecuta una vez al generar un
	// mundo nuevo, y también una vez al cargar un mundo antiguo por si el
	// mod se instaló después de haberlo creado.
	public class DungeonLootSystem : ModSystem
	{
		private bool lockheedLootAdded;

		public override void PostWorldGen()
		{
			AddLockheedToDungeonChests();
			lockheedLootAdded = true;
		}

		// No usamos OnWorldLoad para el caso de "mundo ya existente" porque su orden
		// respecto a LoadWorldData no está garantizado. En su lugar, comprobamos el
		// indicador en PostUpdateWorld: para entonces el mundo (incluidos los datos
		// guardados y los cofres) ya está completamente cargado, así que solo se
		// añadirá el loot una vez por mundo, tanto si es nuevo como si ya existía.
		public override void PostUpdateWorld()
		{
			if (!lockheedLootAdded)
			{
				AddLockheedToDungeonChests();
				lockheedLootAdded = true;
			}
		}

		public override void SaveWorldData(TagCompound tag)
		{
			tag["magikKittyLockheedLootAdded"] = lockheedLootAdded;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			lockheedLootAdded = tag.GetBool("magikKittyLockheedLootAdded");
		}

		private void AddLockheedToDungeonChests()
		{
			int lockheedType = ModContent.ItemType<LockheedItem>();

			for (int i = 0; i < Main.chest.Length; i++)
			{
				Chest chest = Main.chest[i];
				if (chest == null)
					continue;

				if (!IsDungeonChest(chest.x, chest.y))
					continue;

				// 10% de probabilidad por cofre de mazmorra.
				if (!Main.rand.NextBool(10))
					continue;

				for (int slot = 0; slot < chest.item.Length; slot++)
				{
					if (chest.item[slot] == null || chest.item[slot].IsAir)
					{
						chest.item[slot] = new Item();
						chest.item[slot].SetDefaults(lockheedType);
						break;
					}
				}
			}
		}

		// Un cofre se considera "de la mazmorra" si es un contenedor y está
		// rodeado (en un pequeño radio) de paredes propias de la mazmorra,
		// el mismo criterio que usa el propio juego para saber si una zona
		// pertenece a la mazmorra.
		private bool IsDungeonChest(int x, int y)
		{
			if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
				return false;

			if (Main.tile[x, y].TileType != TileID.Containers)
				return false;

			for (int i = x - 4; i <= x + 4; i++)
			{
				for (int j = y - 4; j <= y + 4; j++)
				{
					if (i < 0 || j < 0 || i >= Main.maxTilesX || j >= Main.maxTilesY)
						continue;

					ushort wall = Main.tile[i, j].WallType;
					if (wall < Main.wallDungeon.Length && Main.wallDungeon[wall])
						return true;
				}
			}

			return false;
		}
	}
}
