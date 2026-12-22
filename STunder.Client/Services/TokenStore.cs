namespace STunder.Client.Services;

public partial class TokenStore /// хранит токен приложения   наш JWT
{
    private readonly SessionStore _session = new(); // сохранение токена на диск (DPAPI)

    public string? Token { get; private set; } //свойство в котором лежит токен

    public bool HasToken => !string.IsNullOrWhiteSpace(Token);//проверка есть ли токен 

    public void Set(string token) ///Положить токен. Вызывается после успешного входа:
    {
        Token = token;
        _session.Save(token); // сохраняем токен между запусками
    }

    public bool Load() // прочитать сохранённый токен при запуске приложения
    {
        Token = _session.Load();
        return HasToken;
    }

    public void Clear() // Забыть токен. Вызывается при выходе:
    {
        Token = null;
        _session.Clear(); // удаляем файл сессии
    }
}
