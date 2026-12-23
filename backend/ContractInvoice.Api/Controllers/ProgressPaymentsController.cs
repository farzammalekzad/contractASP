using ContractInvoice.Api.DTOs;
using ContractInvoice.Api.Model;
using ContractInvoice.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

[Authorize(Policy = "Module:ProgressPayments")]
public class ProgressPaymentsController : Controller
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IProgressPaymentService _progressPaymentService;
    private readonly ContractService _contractService;
    private readonly IPaymentDocumentService _paymentService;

    public ProgressPaymentsController(
        IProgressPaymentService progressPaymentService,
        ContractService contractService,
        IPaymentDocumentService paymentService,
        ICurrentUserService currentUserService)
    {
        _progressPaymentService = progressPaymentService;
        _contractService = contractService;
        _paymentService = paymentService;
        _currentUserService = currentUserService;
    }

    public IActionResult Index() => View(_progressPaymentService.GetAll());

    public IActionResult Details(int id)
    {
        var progressPayment =
            _progressPaymentService.GetById(id);

        if (progressPayment == null)
        {
            return NotFound();
        }

        var history = _paymentService.GetProgressPaymentHistory(id);
        if (!history.Succeeded)
            return StatusCode(history.ErrorCode == "NotFound" ? 404 : 503, new { history.ErrorCode, history.Message });
        return View(history.Value);
    }

    [HttpGet]
    public IActionResult Create(int? contractId)
    {
        PopulateContracts(contractId);
        return View(new CreateProgressPaymentDto { ContractId = contractId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProgressPaymentDto dto)
    {
        if (!ModelState.IsValid)
        {
            PopulateContracts(dto.ContractId);
            return View(dto);
        }

        try
        {
            var contract = _contractService.GetById(dto.ContractId);

            if (contract == null)
            {
                ModelState.AddModelError(
                    nameof(dto.ContractId),
                    "قرارداد انتخاب‌شده یافت نشد.");

                PopulateContracts(dto.ContractId);
                return View(dto);
            }

            var personalCode = await _currentUserService.GetPersonalCodeAsync();

            if (string.IsNullOrWhiteSpace(personalCode))
            {
                throw new UnauthorizedAccessException(
                    "کد پرسنلی کاربر جاری شناسایی نشد.");
            }

            var progressPayment = ToEntity(dto);

            progressPayment.CreatedByPersonnelCode = personalCode;

            progressPayment.Header_ContractNo = contract.ContractNo;

            _progressPaymentService.Add(progressPayment);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            PopulateContracts(dto.ContractId);
            return View(dto);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var payment = _progressPaymentService.GetById(id);
        if (payment is null) return NotFound();
        PopulateContracts(payment.ContractId);
        return View(ToDto(payment));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateProgressPaymentDto dto)
    {
        if (!ModelState.IsValid)
        {
            PopulateContracts(dto.ContractId);
            return View(dto);
        }

        try
        {
            var contract = _contractService.GetById(dto.ContractId);

            if (contract == null)
            {
                ModelState.AddModelError(
                    nameof(dto.ContractId),
                    "قرارداد انتخاب‌شده یافت نشد.");

                PopulateContracts(dto.ContractId);
                return View(dto);
            }

            var personalCode = await _currentUserService.GetPersonalCodeAsync();

            if (string.IsNullOrWhiteSpace(personalCode))
            {
                throw new UnauthorizedAccessException(
                    "کد پرسنلی کاربر جاری شناسایی نشد.");
            }

            var progressPayment = ToEntity(dto);
            progressPayment.UpdatedByPersonnelCode = personalCode;
            progressPayment.Header_ContractNo = contract.ContractNo;

            if (_progressPaymentService.Update(id, progressPayment) is null)
                return NotFound();
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            PopulateContracts(dto.ContractId);
            return View(dto);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Delete(int id)
    {
        var payment = _progressPaymentService.GetById(id);
        return payment is null ? NotFound() : View(payment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            var deleted = _progressPaymentService.Delete(id);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "صورت وضعیت با موفقیت حذف شد.";

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;

            return RedirectToAction(nameof(Index));
        }
    }

    private void PopulateContracts(int? selectedContractId) => ViewBag.Contracts = new SelectList(
        _contractService.GetAll().OrderBy(c => c.ContractNo).Select(c => new { c.Id, Name = $"{c.ContractNo} - {c.Topic}" }),
        "Id", "Name", selectedContractId);

    private static ProgressPayment ToEntity(CreateProgressPaymentDto dto) => new()
    {
        ContractId = dto.ContractId, PaymentNo = dto.PaymentNo, Title = dto.Title, PaymentType = dto.PaymentType,
        PeriodStartDate = dto.PeriodStartDate, PeriodEndDate = dto.PeriodEndDate, RequestLetterNo = dto.RequestLetterNo,
        RequestLetterDate = dto.RequestLetterDate, ApprovalLetterNo = dto.ApprovalLetterNo, ApprovalDate = dto.ApprovalDate,
        ProposedAmount = dto.ProposedAmount, ApprovedAmount = dto.ApprovedAmount
    };

    private static UpdateProgressPaymentDto ToDto(ProgressPayment p) => new()
    {
        ContractId = p.ContractId, PaymentNo = p.PaymentNo, Title = p.Title, PaymentType = p.PaymentType,
        PeriodStartDate = p.PeriodStartDate, PeriodEndDate = p.PeriodEndDate, RequestLetterNo = p.RequestLetterNo,
        RequestLetterDate = p.RequestLetterDate, ApprovalLetterNo = p.ApprovalLetterNo, ApprovalDate = p.ApprovalDate,
        ProposedAmount = p.ProposedAmount, ApprovedAmount = p.ApprovedAmount
    };
}
