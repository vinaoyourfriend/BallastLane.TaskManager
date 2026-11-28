using System.Text.Json.Serialization;
using BallastLane.Application.Accounts;

namespace BallastLane.Api.Contracts;

public sealed record SessionResponse(
    bool Authenticated,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] UserAccount? User = null);
