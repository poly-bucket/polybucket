namespace PolyBucket.Api.Features.Authentication.Services;

public interface IOAuthStateStore
{
    string CreateState(string provider);

    bool TryConsumeState(string provider, string state);
}