namespace STunder.Shared;

// Черновой контракт входа. Уточняется при реализации авторизации.
public sealed record LoginRequest(string Login, string Password);
