namespace UdpLess
{
    internal class Program
    {
        private static CancellationTokenSource _cts = new CancellationTokenSource();
        static async Task Main(string[] args)
        {
            var server = new UdpServer(9000);
            _ = server.StartAsync(_cts.Token);
            Console.ReadLine();
            await server.StopAsync();
        }
    }
}
