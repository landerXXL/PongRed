using NetworkMessages;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.Assertions;

public class Server : MonoBehaviour
{

    public NetworkDriver m_Driver;
    public ushort serverPort;
    public NativeList<NetworkConnection> m_Connections;
    public GameObject[] jugadoresSimulados;
    public List<NetworkObject.NetworkPlayer> jugadores;
    public bool juegoEmpezado = false;
    public float velocidadPala;
    public GameObject pelota;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_Driver = NetworkDriver.Create();
        var endpoint = NetworkEndpoint.AnyIpv4;
        endpoint.Port = serverPort;
        if (m_Driver.Bind(endpoint) != 0)
        {
            Debug.LogError("Failed to bind to endpoint."+serverPort);
        }
        else
        {
            m_Driver.Listen();
        }

        m_Connections = new NativeList<NetworkConnection>(16, Allocator.Persistent);
    }

    private void OnConnect(NetworkConnection c)
    {
        m_Connections.Add(c);
        Debug.Log("Accepted a connection");
        
        HandshakeMessage m = new HandshakeMessage();
        m.player.id = m_Connections.Count.ToString();
        SendToClient(JsonUtility.ToJson(m), c);
    }

    private void SendToClient(string message, NetworkConnection c)
    {
        DataStreamWriter writer;
        m_Driver.BeginSend(NetworkPipeline.Null, c, out writer);
        NativeArray<byte> bytes = new NativeArray<byte>(Encoding.ASCII.GetBytes(message), Allocator.Temp);
        writer.WriteBytes(bytes);
        m_Driver.EndSend(writer);
    }

    // Update is called once per frame
    void Update()
    {
        m_Driver.ScheduleUpdate().Complete();

        for(int i = 0; i < m_Connections.Length; i++)
        {
            if (!m_Connections[i].IsCreated)
            {
                m_Connections.RemoveAtSwapBack(i);
                i--;
            }
        }

        NetworkConnection c = m_Driver.Accept();
        while (c != default(NetworkConnection))
        {
            OnConnect(c);
            c = m_Driver.Accept();
        }

        DataStreamReader stream;
        for (int i = 0; i < m_Connections.Length; i++)
        {
            Assert.IsTrue(m_Connections[i].IsCreated);
            NetworkEvent.Type cmd;
            cmd = m_Driver.PopEventForConnection(m_Connections[i], out stream);
            while (cmd != NetworkEvent.Type.Empty)
            {
                if (cmd == NetworkEvent.Type.Data)
                {
                    OnData(stream, i);
                }else if (cmd == NetworkEvent.Type.Disconnect)
                {
                    OnDisconnect(i);
                }

                cmd = m_Driver.PopEventForConnection(m_Connections[i], out stream);

            }
        }
    }

    private void OnData(DataStreamReader stream, int numJugador)
    {
        NativeArray<byte> bytes = new NativeArray<byte>(stream.Length, Allocator.Temp);
        stream.ReadBytes(bytes);
        string recMsg = Encoding.ASCII.GetString(bytes.ToArray());

        NetworkHeader header = JsonUtility.FromJson<NetworkHeader>(recMsg);

        switch (header.command)
        {
            case Commands.HANDSHAKE:
                HandshakeMessage handShakeRecibido = JsonUtility.FromJson<HandshakeMessage>(recMsg);
                Debug.Log("Se ha conectado: "+ handShakeRecibido.player.nombre);
                NetworkObject.NetworkPlayer nuevoJugador = new NetworkObject.NetworkPlayer();
                nuevoJugador.id = handShakeRecibido.player.id;
                nuevoJugador.nombre = handShakeRecibido.player.nombre;
                jugadores.Add(nuevoJugador);
                int numJugadores = jugadores.Count;
                if(numJugadores == 2)
                {
                    Debug.Log("Se han conectado 2 jugadores, enviando mensaje READY");
                    ReadyMessage readyMsg = new ReadyMessage();
                    readyMsg.playerList = jugadores;
                    for(int i = 0; i<numJugadores; i++)
                    {
                        jugadoresSimulados[i].GetComponentInChildren<TextMeshProUGUI>().text = jugadores[i].nombre;
                        SendToClient(JsonUtility.ToJson(readyMsg), m_Connections[i]);
                    }
                }
                break;

            case Commands.PLAYERINPUT:
                //LO PRIMERO SIEMPRE CONVERTIR EL MENSAJE DE JSON A OBJETO
                PlayerInputMsg playerInputMsg = JsonUtility.FromJson<PlayerInputMsg>(recMsg);
                //COMPROBAMOS SI EL JUEGO ESTA EMPEZADO LO DEBERIA EMPEZAMOS
                if (juegoEmpezado == false && playerInputMsg.myInput=="EMPEZAR")
                {
                    //ENVIAMOS A TODOS LOS CLIENTES QUE ALGUIEN A PULSADO LA E QUE COMIENZA EL JUEGO
                    for (int i = 0; i < jugadores.Count; i++)
                    {
                        SendToClient(JsonUtility.ToJson(playerInputMsg), m_Connections[i]);
                    }
                    //HABILITAMOS EL COMIENZO DEL JUEGO CAMBIANDO LA VARIBLE juegoEmpezado a true
                    juegoEmpezado = true;
                    pelota.SetActive(true);
                }else if (juegoEmpezado && playerInputMsg.myInput == "ARRIBA")
                {
                    int indiceJugador = -1;
                    int.TryParse(playerInputMsg.id, out indiceJugador);
                    jugadoresSimulados[indiceJugador-1].transform.Translate(Vector3.right * velocidadPala * Time.deltaTime);
                    int cantidadJugadores = jugadores.Count;
                    MoverPalaMsg moverPalaMsg = new MoverPalaMsg();
                    moverPalaMsg.jugador.id = playerInputMsg.id;
                    moverPalaMsg.jugador.posJugador = jugadoresSimulados[indiceJugador-1].transform.position;
                    for(int i = 0; i < cantidadJugadores; i++)
                    {
                        SendToClient(JsonUtility.ToJson(moverPalaMsg), m_Connections[i]);
                    }
                }else if (juegoEmpezado && playerInputMsg.myInput == "ABAJO")
                {
                    int indiceJugador = -1;
                    int.TryParse(playerInputMsg.id, out indiceJugador);
                    jugadoresSimulados[indiceJugador-1].transform.Translate(Vector3.left * velocidadPala * Time.deltaTime);
                    int cantidadJugadores = jugadores.Count;
                    MoverPalaMsg moverPalaMsg = new MoverPalaMsg();
                    moverPalaMsg.jugador.id = playerInputMsg.id;
                    moverPalaMsg.jugador.posJugador = jugadoresSimulados[indiceJugador-1].transform.position;
                    for (int i = 0; i < cantidadJugadores; i++)
                    {
                        SendToClient(JsonUtility.ToJson(moverPalaMsg), m_Connections[i]);
                    }
                }
                break;

            default:
                Debug.Log("Comando no reconocido");
                break;

        }
    }

    public void EnviarPosPelota(Vector3 pos)
    {
        UpdatePelotaMsg updatePelotaMsg = new UpdatePelotaMsg();
        updatePelotaMsg.posPelota = pos;
        int numJugadores = jugadores.Count;
        for (int i = 0; i < numJugadores; i++)
        {
            SendToClient(JsonUtility.ToJson(updatePelotaMsg), m_Connections[i]);
        }
    }

    private void OnDisconnect(int i)
    {
        Debug.Log("Cliente desconectado");
        m_Connections[i] = default(NetworkConnection);
    }

    public void OnDestroy()
    {
        m_Driver.Dispose();
        m_Connections.Dispose();
    }

    public void EnviarGol(int numJugador)
    {
        GolMsg golMsg = new GolMsg();
        jugadores[numJugador].goles++;
        golMsg.jugador = jugadores[numJugador];
        golMsg.jugador.goles = jugadores[numJugador].goles;
        golMsg.jugador.nombre = jugadores[numJugador].nombre;
        int numJugadores = jugadores.Count;
        for(int i = 0; i < numJugadores; i++)
        {
            SendToClient(JsonUtility.ToJson(golMsg), m_Connections[i]);
        }
    }
}
