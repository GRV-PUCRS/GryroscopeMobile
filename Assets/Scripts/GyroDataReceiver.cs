using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class GyroDataReceiver : MonoBehaviour
{
    [Header("Configuração de Rede")]
    public string ip = "192.168.137.1"; // Porta para escutar
    public int listenPort = 5000; // Porta para escutar
    public bool applyRotation = true; // Se false, só recebe e mostra
    public bool _invertSide = true; // Se false, só recebe e mostra

    [Header("Alvo para Rotacionar")]
    public Transform targetObject; // Objeto que vai girar

    private Socket _socket;
    private Thread receiveThread;
    private volatile float latestEulerX; // Última rotação recebida
    private volatile float latestEulerY; // Última rotação recebida
    private volatile float latestEulerZ; // Última rotação recebida
    private volatile bool dataReceived = false;

    void Start()
    {
        if (targetObject == null)
            targetObject = this.transform;

        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, listenPort);
        _socket.Bind(endPoint);

        receiveThread = new Thread(ReceiveData);
        receiveThread.IsBackground = true;
        receiveThread.Start();

        Debug.Log($"[GyroReceiver] Escutando em {ip}:{listenPort}");
    }

    void Update()
    {
        if (dataReceived && applyRotation)
        {
            // Aplica rotação diretamente (graus)
            var rotation = new Vector3(targetObject.rotation.x, latestEulerZ, targetObject.rotation.z);
            rotation.y = _invertSide ? -rotation.y : rotation.y;
            //rotation.x = -latestEulerY;
            targetObject.rotation = Quaternion.Euler(rotation);
            dataReceived = false;

            Debug.Log($"[GyroReceiver] Rotação aplicada: X={latestEulerX}, Y={latestEulerY}, Z={latestEulerZ}");
        }
    }

    private void ReceiveData()
    {
        try
        {
            EndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = new byte[1024];

            while (true)
            {
                int received = _socket.ReceiveFrom(data, ref remoteEndPoint);
                string message = Encoding.UTF8.GetString(data, 0, received);

                // Espera formato "x,y,z"
                string[] parts = message.Split(';');
                if (parts.Length == 3 &&
                    float.TryParse(parts[0], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(parts[1], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float y) &&
                    float.TryParse(parts[2], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float z))
                {
                    latestEulerX = x;
                    latestEulerY = y;
                    latestEulerZ = z;
                    dataReceived = true;
                }
            }
        }
        catch (SocketException ex)
        {
            Debug.LogWarning("[GyroReceiver] Socket fechado: " + ex.Message);
        }
    }

    void OnApplicationQuit()
    {
        _socket?.Close();
        receiveThread?.Abort();
    }
}
