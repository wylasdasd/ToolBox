using BlazorHelps.Service;
using Tools.Framework.Data;

namespace Tools.Web
{
    public class RequestService : Request
    {
        private readonly IStorage _storage;

        public RequestService(
            HttpClient client,
            IStorage storage,
            IUnauthorizedHandler? unauthorizedHandler = null) : base(client)
        {
            _storage = storage;
            if (unauthorizedHandler != null)
            {
                OnUnauthorizedAsync = unauthorizedHandler.HandleUnauthorizedAsync;
            }
        }

        public override async Task AddHeader()
        {
            var token = await _storage.LoadDataAsync<string>("manager_user_token");
            GlobalData.ClentToken = token;
            if (string.IsNullOrWhiteSpace(token))
                return;

            if (client.DefaultRequestHeaders.Contains("Authorization"))
                client.DefaultRequestHeaders.Remove("Authorization");

            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
        }
    }
}
