using NetworkMessages;
using System.Text;
using TMPro;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.UI;

public class NetworkClient : MonoBehaviour
{
    public NetworkDriver m_Driver;
    public NetworkConnection m_Connection;
    public string serverIP;
    public ushort serverPort;
    public TMP_InputField inputNombre;
    private bool empezar = false;

    public string idPlayer;
    public GameObject panelPrincipal, panelJuego;
    public GameObject[] jugadoresGameObject;
    public GameObject textoEmpeazar;
    public GameObject pelota;
    public GameObject[] marcadores;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Conectar()
    {
        m_Driver = NetworkDriver.Create();
        m_Connection = default(NetworkConnection);
        var endpoint = NetworkEndpoint.Parse(serverIP, serverPort);
        m_Connection = m_Driver.Connect(endpoint);
        empezar = true;

        inputNombre.gameObject.SetActive(false);
        GameObject.Find("Button").SetActive(false);
    }

    private void OnConnect()
    {
        Debug.Log("We are now connected to the server");
    }

    // Update is called once per frame
    void Update()
    {
        if (empezar)
        {

            m_Driver.ScheduleUpdate().Complete();
            if (!m_Connection.IsCreated)
            {
                return;
            }

            DataStreamReader stream;
            NetworkEvent.Type cmd = m_Connection.PopEvent(m_Driver, out stream);
            while (cmd != NetworkEvent.Type.Empty)
            {
                if (cmd == NetworkEvent.Type.Connect)
                {
                    OnConnect();
                }
                else if (cmd == NetworkEvent.Type.Disconnect)
                {
                    OnDisconnect();
                }
                else if (cmd == NetworkEvent.Type.Data)
                {
                    Ondata(stream);
                }
                cmd = m_Connection.PopEvent(m_Driver, out stream);
            }
            //CONTROL DE TECLAS
            if (Input.GetKey(KeyCode.E))
            {
                PlayerInputMsg playerInputMsg = new PlayerInputMsg();
                //ID PLAYER ES EL ID DE LA CONEXION ES QUIEN HA PULSADO
                playerInputMsg.id = idPlayer;
                //AQUI PONEMOS EL COMANDO DE INPUT EMPEZAR
                playerInputMsg.myInput = "EMPEZAR";
                //ENVIAMOS EL MENSAJE AL SERVIDOR
                SendToServer(JsonUtility.ToJson(playerInputMsg));
            }else if (Input.GetKey(KeyCode.DownArrow))
            {
                PlayerInputMsg playerInputMsg = new PlayerInputMsg();
                playerInputMsg.id = idPlayer;
                playerInputMsg.myInput = "ABAJO";
                SendToServer(JsonUtility.ToJson(playerInputMsg));
            }else if (Input.GetKey(KeyCode.UpArrow))
            {
                PlayerInputMsg playerInputMsg = new PlayerInputMsg();
                playerInputMsg.id = idPlayer;
                playerInputMsg.myInput = "ARRIBA";
                SendToServer(JsonUtility.ToJson(playerInputMsg));
            }
        }

        
    }

    private void Ondata(DataStreamReader stream)
    {
        NativeArray<byte> bytes = new NativeArray<byte>(stream.Length, Allocator.Temp);
        stream.ReadBytes(bytes);
        string recMsg = Encoding.ASCII.GetString(bytes.ToArray());

        NetworkHeader header = JsonUtility.FromJson<NetworkHeader>(recMsg);

        switch(header.command)
        {
            case Commands.HANDSHAKE:
                HandshakeMessage handShakeRecibido = JsonUtility.FromJson<HandshakeMessage>(recMsg);
                HandshakeMessage handShakeEnviar = new HandshakeMessage();
                idPlayer = handShakeRecibido.player.id;
                handShakeEnviar.player.id = idPlayer;
                handShakeEnviar.player.nombre = inputNombre.text;
                SendToServer(JsonUtility.ToJson(handShakeEnviar));
                break;

            case Commands.READY:
                ReadyMessage readyMsg = JsonUtility.FromJson<ReadyMessage>(recMsg);
                panelPrincipal.SetActive(false);
                int numPlayers = readyMsg.playerList.Count;
                panelJuego.SetActive(true);
                for (int i = 0; i<numPlayers;i++)
                {
                    jugadoresGameObject[i].GetComponentInChildren<TextMeshProUGUI>().text = readyMsg.playerList[i].nombre;
                }
                break;

            case Commands.PLAYERINPUT:
                PlayerInputMsg playerInputMsg = JsonUtility.FromJson<PlayerInputMsg>(recMsg);
                if (playerInputMsg.myInput=="EMPEZAR")
                {
                    textoEmpeazar.SetActive(false);
                    pelota.SetActive(true);
                }
                break;

            case Commands.MOVERPALA:
                MoverPalaMsg moverPalaMsg = JsonUtility.FromJson<MoverPalaMsg>(recMsg);
                int idJugador = -1;
                int.TryParse(moverPalaMsg.jugador.id, out idJugador);
                jugadoresGameObject[idJugador-1].transform.position = moverPalaMsg.jugador.posJugador;
                break;

            case Commands.UPDATE_PELOTA:
                UpdatePelotaMsg updatePelotaMsg = JsonUtility.FromJson<UpdatePelotaMsg>(recMsg);
                pelota.transform.position = updatePelotaMsg.posPelota;
                SendToServer(JsonUtility.ToJson(updatePelotaMsg));
                break;

            case Commands.GOL:
                GolMsg golMsg = JsonUtility.FromJson<GolMsg>(recMsg);
                int idGoleador;
                int.TryParse(golMsg.jugador.id, out idGoleador);
                marcadores[idGoleador-1].GetComponent<TextMeshProUGUI>().text = golMsg.jugador.goles+"";
                Debug.Log("gol de " + golMsg.jugador.nombre);
                break;

            default:
                Debug.Log("Comando no reconocido");
                break;
        }
    }

    private void OnDisconnect()
    {
        Debug.Log("Desconectadno.......");
        m_Connection = default(NetworkConnection);
    }

    public void OnDestroy()
    {
        m_Driver.Dispose();
    }

    private void SendToServer(string message)
    {
        DataStreamWriter writer;
        m_Driver.BeginSend(NetworkPipeline.Null, m_Connection, out writer);
        NativeArray<byte> bytes = new NativeArray<byte>(Encoding.ASCII.GetBytes(message), Allocator.Temp);
        writer.WriteBytes(bytes);
        m_Driver.EndSend(writer);
    }
}
