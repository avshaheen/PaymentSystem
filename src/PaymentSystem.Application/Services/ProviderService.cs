using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.Application.Services;

public class ProviderService
{
    private readonly IPaymentProviderRepository providerRepository;
    private readonly IUnitOfWork unitOfWork;

    public ProviderService(
        IPaymentProviderRepository providerRepository,
        IUnitOfWork unitOfWork)
    {
        this.providerRepository = providerRepository;
        this.unitOfWork = unitOfWork;
    }

    public async Task<ServiceReply<List<ProviderVM>>> GetProvidersAsync(CancellationToken cancellationToken = default)
    {
        var providers = await providerRepository.GetAllAsync(cancellationToken);

        return ServiceReply<List<ProviderVM>>.Success(providers.Select(ProviderVM.From).ToList());
    }

    public async Task<ServiceReply<ProviderVM>> GetProviderAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var provider = await providerRepository.GetByIdAsync(providerId, cancellationToken);

        return provider is null
            ? ServiceReply<ProviderVM>.Failure(ReplyCode.ProviderNotFound, $"Payment provider {providerId} was not found.")
            : ServiceReply<ProviderVM>.Success(ProviderVM.From(provider));
    }

    public async Task<ServiceReply<ProviderVM>> CreateProviderAsync(CreateProviderVM model, CancellationToken cancellationToken = default)
    {
        var code = model.Code.Trim().ToUpperInvariant();
        if (await providerRepository.CodeExistsAsync(code, cancellationToken))
        {
            return ServiceReply<ProviderVM>.Failure(ReplyCode.ProviderCodeAlreadyExists, $"A provider with code '{code}' already exists.");
        }

        PaymentProvider provider;
        try
        {
            provider = PaymentProvider.Create(code, model.Name, model.SupportedCurrencies, model.IsActive);
        }
        catch (DomainException ex)
        {
            return ServiceReply<ProviderVM>.Failure(ReplyCode.ValidationError, ex.Message);
        }

        providerRepository.Add(provider);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceReply<ProviderVM>.Success(ProviderVM.From(provider), ReplyCode.ProviderCreated);
    }

    public async Task<ServiceReply<ProviderVM>> UpdateProviderAsync(int providerId, UpdateProviderVM model, CancellationToken cancellationToken = default)
    {
        var provider = await providerRepository.GetByIdAsync(providerId, cancellationToken);
        if (provider is null)
        {
            return ServiceReply<ProviderVM>.Failure(ReplyCode.ProviderNotFound, $"Payment provider {providerId} was not found.");
        }

        try
        {
            provider.Update(model.Name, model.SupportedCurrencies, model.IsActive);
        }
        catch (DomainException ex)
        {
            return ServiceReply<ProviderVM>.Failure(ReplyCode.ValidationError, ex.Message);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceReply<ProviderVM>.Success(ProviderVM.From(provider));
    }
}
