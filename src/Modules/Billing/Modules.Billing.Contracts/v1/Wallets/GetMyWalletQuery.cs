using GhaylGeo.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
