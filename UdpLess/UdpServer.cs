using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Shared1;

namespace UdpLess
{
    public class UdpServer
    {
        List<IPEndPoint> remoteEndPoints = new List<IPEndPoint>();
        private readonly IPEndPoint _serverEndPoint;
        private readonly UdpClient _udpClient;

        private bool _started = false;
        private CancellationTokenSource _cts = new CancellationTokenSource();

        public UdpServer(int port)
        {
            _serverEndPoint = new IPEndPoint(IPAddress.Any, port);
            _udpClient = new UdpClient(_serverEndPoint);
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (_started) return;

            _cts = new CancellationTokenSource();
            var linketToken = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _cts.Token);
            _started = true;
            await ReceiveAsync(linketToken.Token);
        }

        public Task StopAsync()
        {
            if (!_started) return Task.CompletedTask;

            _started = false;
            _cts.Cancel();
            Console.WriteLine("Сервер остановлен");
            return Task.CompletedTask;
        }

        private async Task ReceiveAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine($"Сервер запущен: {_udpClient.Client.LocalEndPoint}");
            while (!cancellationToken.IsCancellationRequested)
            {
                var result = await _udpClient.ReceiveAsync(cancellationToken);

                remoteEndPoints.Add(result.RemoteEndPoint);
                var remoteEndPoint = result.RemoteEndPoint;
                var requestBytes = result.Buffer;
                Console.WriteLine($"Входящее подключение {remoteEndPoint}");

                _ = ClientHanlderAsync(remoteEndPoint, requestBytes, cancellationToken);
            }
        }

        private async Task ClientHanlderAsync(IPEndPoint remoteEndPoint, byte[] requestBytes, CancellationToken cancellationToken)
        {
            var requestString = Encoding.UTF8.GetString(requestBytes);
            Console.WriteLine(requestString);
            var request = JsonSerializer.Deserialize<Request>(requestString);

            Response response = request.Method switch
            {
                RequestMethod.Time => new Response(ResponseStatusCode.Ok, DateTime.Now.ToString()),
                _ => new Response(ResponseStatusCode.Failed, "Команда не распознана")
            };

            var responseString = JsonSerializer.Serialize(response);
            var responseBytes = Encoding.UTF8.GetBytes(responseString);

            foreach (var item in remoteEndPoints)
            {
                await _udpClient.SendAsync(responseBytes, item, cancellationToken);
            }
            //await _udpClient.SendAsync(responseBytes, remoteEndPoint, cancellationToken);
        }
    }
}