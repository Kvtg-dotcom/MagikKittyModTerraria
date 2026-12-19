using System;
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Projectiles;
using Terraria.Localization;

namespace MagikKittyMod.Common.Systems
{
	// Mensajes de red de los portales de Magik.
	//
	// En multijugador, cada cliente solo tiene cargada la parte del mundo que esta cerca de
	// el, y el servidor solo le manda el terreno de alrededor de DONDE ESTA. Por eso:
	//
	//  1) Las busquedas que recorren el mundo (Inframundo, biomas, Mazmorra) las hace el
	//     SERVIDOR, que tiene el mundo entero.
	//  2) Antes de teletransportar a un jugador, el servidor le manda el terreno del sitio
	//     de llegada. Como los mensajes llegan en orden, cuando el jugador recibe la
	//     respuesta ya tiene el terreno y puede teletransportarse sin caer al vacio.
	//
	//   cliente -> servidor: "busca el Inframundo debajo de este punto"   (HellPositionRequest)
	//   servidor -> cliente: "el sitio seguro es este"                    (HellPositionResult)
	//   cliente -> servidor: "busca este destino del menu de biomas"      (BiomeRequest)
	//   servidor -> cliente: terreno + "el destino es este" / "no hay"    (BiomeResult)
	//   cliente -> servidor: "voy a viajar a este punto, mandame el terreno" (PreloadRequest)
	//   servidor -> cliente: terreno + "ya puedes viajar"                 (PreloadReady)
	//
	// Los numeros de mensaje empiezan en 200 para no chocar con los que ya tengas.
	// MagikKittyMod.HandlePacket tiene que llamar a MagikNet.HandlePacket.
	public static class MagikNet
	{
		public const byte HellPositionRequest = 200;
		public const byte HellPositionResult = 201;
		public const byte BiomeRequest = 202;
		public const byte BiomeResult = 203;
		public const byte PreloadRequest = 204;
		public const byte PreloadReady = 205;

		// Las respuestas que llegan al cliente se ejecutan en el hilo principal del juego
		// (en MagikNetSystem), no en el de red, para no tocar el mundo desde otro hilo.
		private static readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

		private static void RunOnMainThread(Action action)
		{
			mainThreadQueue.Enqueue(action);
		}

		internal static void RunPending()
		{
			while (mainThreadQueue.TryDequeue(out Action action))
				action();
		}

		// Devuelve true si el mensaje era de los portales de Magik (y ya esta tratado).
		public static bool HandlePacket(byte messageType, BinaryReader reader, int whoAmI)
		{
			switch (messageType)
			{
				case HellPositionRequest:
					ReadHellPositionRequest(reader, whoAmI);
					return true;
				case HellPositionResult:
					ReadHellPositionResult(reader);
					return true;
				case BiomeRequest:
					ReadBiomeRequest(reader, whoAmI);
					return true;
				case BiomeResult:
					ReadBiomeResult(reader);
					return true;
				case PreloadRequest:
					ReadPreloadRequest(reader, whoAmI);
					return true;
				case PreloadReady:
					ReadPreloadReady(reader);
					return true;
			}

			return false;
		}

		private static ModPacket NewPacket(byte messageType)
		{
			ModPacket packet = ModContent.GetInstance<MagikKittyMod>().GetPacket();
			packet.Write(messageType);
			return packet;
		}

		// ---------------- Cliente -> servidor ----------------

		public static void SendHellPositionRequest(Vector2 worldTarget)
		{
			ModPacket packet = NewPacket(HellPositionRequest);
			packet.Write(worldTarget.X);
			packet.Write(worldTarget.Y);
			packet.Send();
		}

		public static void SendBiomeRequest(int biomeIndex, Vector2 savedSpot, int spawnX, int spawnY)
		{
			ModPacket packet = NewPacket(BiomeRequest);
			packet.Write((byte)biomeIndex);
			packet.Write(savedSpot.X);
			packet.Write(savedSpot.Y);
			packet.Write(spawnX);
			packet.Write(spawnY);
			packet.Send();
		}

		public static void SendPreloadRequest(Vector2 destination)
		{
			ModPacket packet = NewPacket(PreloadRequest);
			packet.Write(destination.X);
			packet.Write(destination.Y);
			packet.Send();
		}

		// ---------------- Servidor ----------------

		// Manda al jugador el terreno de las secciones (200 x 150 bloques) que rodean un punto:
		// la del propio punto y las vecinas. Hay que llamarlo ANTES de enviarle la respuesta.
		private static void SendTerrainAround(int toClient, Vector2 worldPosition)
		{
			int sectionX = Netplay.GetSectionX((int)(worldPosition.X / 16f));
			int sectionY = Netplay.GetSectionY((int)(worldPosition.Y / 16f));

			int x0 = Math.Max(sectionX - 1, 0);
			int x1 = Math.Min(sectionX + 1, Main.maxSectionsX - 1);
			int y0 = Math.Max(sectionY - 1, 0);
			int y1 = Math.Min(sectionY + 1, Main.maxSectionsY - 1);

			for (int x = x0; x <= x1; x++)
			{
				for (int y = y0; y <= y1; y++)
					NetMessage.SendSection(toClient, x, y);
			}

			// Le dice al cliente que recalcule la apariencia de los bloques que acaba de recibir.
			NetMessage.SendData(MessageID.TileFrameSection, toClient, -1, null, x0, y0, x1, y1);
		}

		private static void ReadHellPositionRequest(BinaryReader reader, int whoAmI)
		{
			float targetX = reader.ReadSingle();
			float targetY = reader.ReadSingle();

			if (Main.netMode != NetmodeID.Server)
				return;

			Vector2 hellPosition = MagikPortalHelper.FindHellPosition(targetX);

			ModPacket packet = NewPacket(HellPositionResult);
			packet.Write(targetX);
			packet.Write(targetY);
			packet.Write(hellPosition.X);
			packet.Write(hellPosition.Y);
			packet.Send(toClient: whoAmI);
		}

		private static void ReadBiomeRequest(BinaryReader reader, int whoAmI)
		{
			int biomeIndex = reader.ReadByte();
			Vector2 savedSpot = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			int spawnX = reader.ReadInt32();
			int spawnY = reader.ReadInt32();

			if (Main.netMode != NetmodeID.Server)
				return;

			Player owner = Main.player[whoAmI];
			Vector2? destination = MagikPortalHelper.ResolveDestination(owner, biomeIndex, savedSpot, spawnX, spawnY, out string error);

			// Primero el terreno del destino, luego la respuesta: asi, cuando el jugador
			// reciba la respuesta, ya tiene cargado el sitio al que va.
			if (destination.HasValue)
				SendTerrainAround(whoAmI, destination.Value);

			ModPacket packet = NewPacket(BiomeResult);
			packet.Write(destination.HasValue);

			if (destination.HasValue)
			{
				packet.Write(destination.Value.X);
				packet.Write(destination.Value.Y);
			}
			else
			{
				packet.Write(error ?? "No se ha encontrado un sitio seguro para ese destino.");
			}

			packet.Send(toClient: whoAmI);
		}

		private static void ReadPreloadRequest(BinaryReader reader, int whoAmI)
		{
			Vector2 destination = new Vector2(reader.ReadSingle(), reader.ReadSingle());

			if (Main.netMode != NetmodeID.Server)
				return;

			SendTerrainAround(whoAmI, destination);

			ModPacket packet = NewPacket(PreloadReady);
			packet.Write(destination.X);
			packet.Write(destination.Y);
			packet.Send(toClient: whoAmI);
		}

		// ---------------- Cliente ----------------

		private static void ReadHellPositionResult(BinaryReader reader)
		{
			Vector2 worldTarget = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			Vector2 hellPosition = new Vector2(reader.ReadSingle(), reader.ReadSingle());

			if (Main.netMode == NetmodeID.Server)
				return;

			RunOnMainThread(() => MagikPortalHelper.SpawnPortalPair(Main.LocalPlayer, worldTarget, hellPosition));
		}

		private static void ReadBiomeResult(BinaryReader reader)
		{
			bool found = reader.ReadBoolean();
			Vector2 destination = Vector2.Zero;
			string error = null;

			if (found)
				destination = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			else
				error = reader.ReadString();

			if (Main.netMode == NetmodeID.Server)
				return;

			RunOnMainThread(() =>
			{
				Player player = Main.LocalPlayer;

				// Ya ha llegado la respuesta: el menu puede volver a abrirse si hace falta.
				player.GetModPlayer<MagikSpotsPlayer>().biomeRequestPendingTicks = 0;

				if (!found)
				{
					Main.NewText(error, 255, 90, 90);
					return;
				}

				MagikPortalHelper.AcceptBiomeDestination(player, destination);
			});
		}

		private static void ReadPreloadReady(BinaryReader reader)
		{
			reader.ReadSingle();
			reader.ReadSingle();

			if (Main.netMode == NetmodeID.Server)
				return;

			RunOnMainThread(() => MagikPortalHelper.CompletePendingTravel(Main.LocalPlayer));
		}
	}

	// Ejecuta en el hilo principal las respuestas de red que MagikNet ha ido guardando.
	public class MagikNetSystem : ModSystem
	{
		public override void PostUpdateEverything()
		{
			MagikNet.RunPending();
		}
	}
}