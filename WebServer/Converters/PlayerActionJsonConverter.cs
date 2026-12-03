using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Converters
{
    public class PlayerActionJsonConverter : JsonConverter<PlayerActionRequest>
    {
        private static readonly IReadOnlyDictionary<SubmitPlayerAction, Type> PayloadMap =
            new Dictionary<SubmitPlayerAction, Type>
            {
                [SubmitPlayerAction.DIRECTOR_SELECT_CANDIDATE] = typeof(SelectCandidateRequest),
                [SubmitPlayerAction.OVERTIME_ACTION] = typeof(OvertimeActionRequest),
                [SubmitPlayerAction.OVERTIME_PARAMETERIZED_ACTION] = typeof(ParameterizedOvertimeActionRequest)
            };

        public override bool CanWrite => false;

        public override PlayerActionRequest? ReadJson(JsonReader reader,
            Type objectType,
            PlayerActionRequest? existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if(reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            JObject jObject = JObject.Load(reader);

            if(!jObject.TryGetValue(nameof(PlayerActionRequest.ActionType),
                    StringComparison.OrdinalIgnoreCase,
                    out JToken? actionToken))
            {
                throw new JsonSerializationException("[actionType] field is missing.");
            }

            SubmitPlayerAction actionType = actionToken.ToObject<SubmitPlayerAction>(serializer);
            if(!Enum.IsDefined(actionType))
            {
                throw new JsonSerializationException(
                    $"Invalid value [actionType]: {actionToken}. The player action does not exist.");
            }

            // If no specific type found - fallback with the simple player action request
            Type targetType = PayloadMap.TryGetValue(actionType, out Type? specificType)
                ? specificType
                : typeof(SimplePlayerActionRequest);

            using JsonReader targetReader = jObject.CreateReader();
            return (PlayerActionRequest?)serializer.Deserialize(targetReader, targetType);
        }

        public override void WriteJson(JsonWriter writer,
            PlayerActionRequest? value,
            JsonSerializer serializer)
        {
            throw new NotSupportedException("(CanWrite = false) is used.");
        }
    }
}