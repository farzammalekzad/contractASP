using ContractInvoice.Api.DTOs;
using ContractInvoice.Api.Model;
using ContractInvoice.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

[Authorize(Policy = "Module:Contracts")]
public class ContractsController : Controller
{
    private readonly ContractService _contractService;
    private readonly PrincipalService _principalService;
    private readonly ICurrentUserService _currentUserService;

    public ContractsController(
        ContractService contractService,
        PrincipalService principalService,
        ICurrentUserService currentUserService)
    {
        _contractService = contractService;
        _principalService = principalService;
        _currentUserService = currentUserService;
    }

    // INDEX
    public IActionResult Index()
    {
        return View(_contractService.GetAllWithPrincipal());
    }

    // CREATE - GET
    
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.CurrentUserFullName =
            await _currentUserService.GetCurrentUserFullNameAsync()
            ?? "کاربر شناسایی نشد";

        LoadRelatedContracts();
        LoadPrincipals();
        await LoadPersonnel();

        return View(new CreateContractDto());
    }
    

    // CREATE - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateContractDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CurrentUserFullName =
                await _currentUserService.GetCurrentUserFullNameAsync()
                ?? "کاربر شناسایی نشد";
            LoadRelatedContracts(dto.ContractNoRelation);
            LoadPrincipals(dto.PrincipalId);
            await LoadPersonnel(
                dto.ProjectManagerPersonelCode,
                dto.SponsorPersonelCode);
            return View(dto);
        }

        try
        {
            var contract = MapToContract(dto);

            await _contractService.Add(contract);

            TempData["SuccessMessage"] =
                "قرارداد با موفقیت ثبت شد.";

            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(
                string.Empty, ex.Message);
            ViewBag.CurrentUserFullName =
                await _currentUserService.GetCurrentUserFullNameAsync()
                ?? "کاربر شناسایی نشد";
            LoadRelatedContracts(dto.ContractNoRelation);
            LoadPrincipals(dto.PrincipalId);
            await LoadPersonnel(
                dto.ProjectManagerPersonelCode,
                dto.SponsorPersonelCode);
            return View(dto);
        }
    }

    // DETAILS
    public IActionResult Details(int id)
    {
        var contract = _contractService.GetById(id);

        if (contract == null)
        {
            return NotFound();
        }

        return View(contract);
    }

    // EDIT - GET
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var contract = _contractService.GetById(id);

        if (contract == null)
        {
            return NotFound();
        }

        ViewBag.ContractId = id;

        var dto = new UpdateContractDto
        {
            ContractNo = contract.ContractNo,
            Topic = contract.Topic,
            ProjectCode = contract.ProjectCode,
            Price = contract.Price,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            ProjectManagerPersonelCode =
                contract.ProjectManagerPersonelCode,
            ContractYear = contract.ContractYear,
            Status = contract.Status,
            SponsorPersonelCode =
                contract.SponsorPersonelCode,
            PrincipalName = contract.PrincipalName,
            PrincipalId = contract.PrincipalId ?? 0,
            EblaghLetterNo = contract.EblaghLetterNo,
            EblaghLetterDate = contract.EblaghLetterDate,
            Type = ContractTypeMapper.ToDisplay(contract.Type),
            ContractNoRelation =
                contract.ContractNoRelation,
            OutSourcePrice = contract.OutSourcePrice,
            LogSavePersonalCode =
                contract.LogSavePersonalCode,
            AdvancePaymentAmount =
                contract.AdvancePaymentAmount
        };
        LoadRelatedContracts(dto.ContractNoRelation);
        LoadPrincipals(dto.PrincipalId);
        return View(dto);
    }

    // EDIT - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, UpdateContractDto dto)
    {
        ViewBag.ContractId = id;

        if (!ModelState.IsValid)
        {
            LoadRelatedContracts(dto.ContractNoRelation);
            LoadPrincipals(dto.PrincipalId);
            return View(dto);
        }

        try
        {
            var updatedContract = MapToContract(dto);

            var result = _contractService.Update(
                id, updatedContract);

            if (result == null)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "قرارداد با موفقیت ویرایش شد.";

            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(
                string.Empty, ex.Message);
            
            LoadRelatedContracts(dto.ContractNoRelation);
            LoadPrincipals(dto.PrincipalId);
            return View(dto);
        }
    }

    // DELETE - GET
    [HttpGet]
    public IActionResult Delete(int id)
    {
        var contract = _contractService.GetById(id);

        return contract == null
            ? NotFound()
            : View(contract);
    }

    // DELETE - POST
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            var deleted = _contractService.DeleteById(id);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "قرارداد با موفقیت حذف شد.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (DbUpdateException ex) when (IsContractFinancialForeignKeyViolation(ex))
        {
            TempData["ErrorMessage"] =
                "این قرارداد به سوابق مالی وابسته است و قابل حذف نیست. لطفاً صفحه را تازه‌سازی کنید.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static bool IsContractFinancialForeignKeyViolation(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException { Number: 547 } sql)
            return false;

        return sql.Message.Contains("FK_invoice_Header_ContractId", StringComparison.OrdinalIgnoreCase) ||
            sql.Message.Contains("FK_PaymentContractAllocations_Header_ContractId", StringComparison.OrdinalIgnoreCase);
    }

    private void LoadRelatedContracts(string? selectedContractNo = null)
    {
        ViewBag.RelatedContracts = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _contractService.GetAll()
                .Where(c => c.Type == "INCOME" || c.Type == "INTERNAL")
                .OrderBy(c => c.ContractNo)
                .Select(c => new
                {
                    c.ContractNo,
                    DisplayText = c.ContractNo + " - " + c.Topic
                }),
            "ContractNo",
            "DisplayText",
            selectedContractNo
        );
    }

    private async Task LoadPersonnel(
        string? selectedProjectManager = null,
        string? selectedSponsor = null)
    {
        var personnel = await _currentUserService.GetAllPersonnelAsync();

        ViewBag.ProjectManagers = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            personnel,
            "HrmPersonelCode",
            "FullName",
            selectedProjectManager
        );

        ViewBag.Sponsors = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            personnel,
            "HrmPersonelCode",
            "FullName",
            selectedSponsor
        );
    }

    private void LoadPrincipals(int? selectedPrincipalId = null)
    {
        ViewBag.Principals = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _principalService.GetAll()
                .Where(p => p.Active)
                .OrderBy(p => p.Name),
            "Id",
            "Name",
            selectedPrincipalId
        );
    }

    // SHARED MAPPING METHOD
    private static Contract MapToContract(
        ContractFieldsDto dto)
    {
        return new Contract
        {
            ContractNo = dto.ContractNo,
            Topic = dto.Topic,
            ProjectCode = dto.ProjectCode,
            Price = dto.Price,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            ProjectManagerPersonelCode =
                dto.ProjectManagerPersonelCode,
            ContractYear = dto.ContractYear,
            Status = dto.Status,
            SponsorPersonelCode =
                dto.SponsorPersonelCode,
            PrincipalId = dto.PrincipalId,
            PrincipalName = dto.PrincipalName,
            EblaghLetterNo = dto.EblaghLetterNo,
            EblaghLetterDate = dto.EblaghLetterDate,
            Type = dto.Type,
            ContractNoRelation =
                dto.ContractNoRelation,
            OutSourcePrice = dto.OutSourcePrice,
            AdvancePaymentAmount =
                dto.AdvancePaymentAmount,

            Active = dto.Status == "جاری"
        };
    }
}