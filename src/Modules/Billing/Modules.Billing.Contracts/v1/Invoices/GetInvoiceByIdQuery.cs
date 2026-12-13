using GhaylGeo.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;
