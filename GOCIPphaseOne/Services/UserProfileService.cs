using GOCIPphaseOne.Models;
using Supabase.Gotrue;
using Supabase.Postgrest.Models;
using System.Text.Json;

namespace GOCIPphaseOne.Services
{
    public class UserProfileService
    {
        private readonly Supabase.Client _client;

        public UserProfileService(Supabase.Client client)
        {
            _client = client;
        }

        // Always pass the user’s access token so RLS knows who is calling
        private void AttachToken(string accessToken)
        {
            // This sets the Authorization: Bearer <token> header on PostgREST calls
            _client.Auth.SetSession(accessToken, null);
        }

        private T? Sanitize<T>(T model) where T : class
        {
            if (model == null) return null;
            var json = JsonSerializer.Serialize(model);
            return JsonSerializer.Deserialize<T>(json);
        }

        public async Task<UserProfile?> GetUserProfileAsync(Guid userId, string accessToken)
        {
            AttachToken(accessToken);
            var response = await _client.From<UserProfile>()
                                        // FIX: Convert the Guid to a string for the filter.
                                        .Filter("user_id", Supabase.Postgrest.Constants.Operator.Equals, userId.ToString())
                                        .Single();

            // FIX: Sanitize the returned model to prevent JSON serialization errors in the controller.
            return Sanitize(response);
        }

        public async Task<UserProfile> CreateUserProfileAsync(UserProfile profile, string accessToken)
        {
            AttachToken(accessToken);
            var response = await _client.From<UserProfile>()
                                        .Insert(profile);

            // FIX: Sanitize the returned model to prevent JSON serialization errors in the controller.
            var sanitizedModel = Sanitize(response.Models.First());
            return sanitizedModel!;
        }

        public async Task<UserProfile> UpsertUserProfileAsync(UserProfile profile, string accessToken)
        {
            AttachToken(accessToken);
            // Upsert by primary key (user_id)
            var response = await _client.From<UserProfile>()
                                        .Upsert(profile);

            // FIX: Sanitize the returned model to prevent JSON serialization errors in the controller.
            var sanitizedModel = Sanitize(response.Models.First());
            return sanitizedModel!;
        }
    }
}
