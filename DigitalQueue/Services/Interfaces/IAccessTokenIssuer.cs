namespace DigitalQueue.Services;

public interface IAccessTokenIssuer
{
    string Issue(User user);
}
