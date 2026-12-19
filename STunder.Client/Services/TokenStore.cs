namespace STunder.Client.Services;

public partial class TokenStore /// хранит токен приложения   наш JWT
{
    public string? Token { get; private set; } //свойство в котором лежит токен

    public bool HasToken => !string.IsNullOrWhiteSpace(Token);//проверка есть ли токен 

    public void Set(string token) => Token = token;///Положить токен. Вызывается после успешного входа:

    public void Clear() => Token = null; // Забыть токен. Вызывается при выходе:
}