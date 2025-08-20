using System.Net;
using System.Net.Sockets;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GyroDataSender : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_InputField _inputIp;
    [SerializeField] private TMP_InputField _inputPort;
    [SerializeField] private TMP_InputField _inputFrequece;
    [SerializeField] private TextMeshProUGUI _txtGyroData;
    [SerializeField] private Button _btnConnect;
    [SerializeField] private Button _btnDisconnect;
    [SerializeField] private Button _btnSetOrigin;

    private Socket _socket;
    private bool _isConnected = false;

    private Vector3 _rotationOffset;

    // Controle de frequência
    private float _frequency = 10f; // valor padrão (10 envios/s)
    private float _sendInterval;    // intervalo entre envios em segundos
    private float _timeSinceLastSend;

    EndPoint _endPoint;

    private void Awake()
    {
        _inputFrequece.onValueChanged.AddListener(HandleFrequenceChanged);

        _btnConnect.onClick.AddListener(StartConnection);
        _btnDisconnect.onClick.AddListener(StopConnection);
        _btnSetOrigin.onClick.AddListener(SetOrigin);

        _btnConnect.interactable = true;
        _btnDisconnect.interactable = false;

        _rotationOffset = Vector3.zero;
    }

    void Start()
    {
        // Ativa o giroscópio (somente funciona em dispositivos que possuem um)
        Input.gyro.enabled = true;
    }

    private void StartConnection()
    {
        // Cria cliente UDP
        if (_socket != null)
        {
            _socket.Close();
        }

        string ip = _inputIp.text;
        int port = int.Parse(_inputPort.text);

        _endPoint = new IPEndPoint(IPAddress.Parse(ip), port);
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

        _isConnected = true;

        _btnConnect.interactable = false;
        _btnDisconnect.interactable = true;
    }

    private void SetOrigin()
    {
        Quaternion deviceRotation = Input.gyro.attitude;
        Quaternion correctedRotation = new Quaternion(deviceRotation.x, deviceRotation.y, -deviceRotation.z, -deviceRotation.w);
        _rotationOffset = correctedRotation.eulerAngles;
    }

    private void HandleFrequenceChanged(string strFrequence)
    {
        if (float.TryParse(strFrequence, out float freq) && freq > 0)
        {
            _frequency = freq;
        }
        else
        {
            _frequency = 10f; // valor padrão se inválido
        }

        _sendInterval = 1f / _frequency;
        _timeSinceLastSend = 0f;
    }


    void Update()
    {
        if (_isConnected)
        {
            _timeSinceLastSend += Time.deltaTime;

            if (_timeSinceLastSend >= _sendInterval)
            {
                _timeSinceLastSend = 0f; // reseta o timer

                Quaternion deviceRotation = Input.gyro.attitude;
                Quaternion correctedRotation = new Quaternion(deviceRotation.x, deviceRotation.y, -deviceRotation.z, -deviceRotation.w);
                Vector3 euler = correctedRotation.eulerAngles - _rotationOffset;

                // Monta string com dados
                string message = $"{euler.x:F4};{euler.y:F4};{euler.z:F4}";

                // Converte para bytes
                byte[] data = Encoding.UTF8.GetBytes(message);

                // Envia via UDP
                _socket.SendTo(data, _endPoint);

                _txtGyroData.text = $"{euler}";
            }
        }
    }

    public void StopConnection()
    {
        if (_socket != null)
        {
            _socket.Close();
            _socket = null;
        }

        _isConnected = false;


        _btnConnect.interactable = true;
        _btnDisconnect.interactable = false;
    }

    void OnApplicationQuit()
    {
        if (_socket != null)
        {
            _socket.Close();
        }
    }
}
