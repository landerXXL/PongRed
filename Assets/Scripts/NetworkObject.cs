using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace NetworkObject
{
    [System.Serializable]
    public class NetworkObject
    {
        public string id;
    }

    [System.Serializable]
    public class NetworkPlayer : NetworkObject
    {
        public Vector3 posJugador;
        public string nombre;
        public int goles = 0;
    }
}

namespace NetworkMessages
{
    public enum Commands
    {
        HANDSHAKE,
        READY,
        PLAYERINPUT,
        MOVERPALA,
        UPDATE_PELOTA,
        GOL
    }

    [System.Serializable]
    public class NetworkHeader
    {
        public Commands command;
    }

    [System.Serializable]
    public class HandshakeMessage : NetworkHeader
    {
        public NetworkObject.NetworkPlayer player;

        public HandshakeMessage()
        {
            command = Commands.HANDSHAKE;
            player = new NetworkObject.NetworkPlayer();
        }
    }

    [System.Serializable]
    public class ReadyMessage : NetworkHeader
    {
        public List<NetworkObject.NetworkPlayer> playerList;
        
        public ReadyMessage()
        {
            command = Commands.READY;
            playerList = new List<NetworkObject.NetworkPlayer>();
        }
    }

    [System.Serializable]
    public class PlayerInputMsg : NetworkHeader
    {
        public string id;
        public string myInput;

        public PlayerInputMsg()
        {
            command = Commands.PLAYERINPUT;
            myInput = "";
            id = "-1";
            
        }
    }

    [System.Serializable]
    public class MoverPalaMsg : NetworkHeader
    {
        public NetworkObject.NetworkPlayer jugador;
        public MoverPalaMsg()
        {
            command = Commands.MOVERPALA;
            jugador = new NetworkObject.NetworkPlayer();
        }
    }
    [System.Serializable]
    public class UpdatePelotaMsg : NetworkHeader
    {
        public Vector3 posPelota;
        public UpdatePelotaMsg()
        {
            command = Commands.UPDATE_PELOTA;
            posPelota = Vector3.zero;
        }
    }

    [System.Serializable]
    public class GolMsg : NetworkHeader
    {
        public NetworkObject.NetworkPlayer jugador;

        public GolMsg()
        {
            command = Commands.GOL;
            jugador = new NetworkObject.NetworkPlayer();
        }
    }
}