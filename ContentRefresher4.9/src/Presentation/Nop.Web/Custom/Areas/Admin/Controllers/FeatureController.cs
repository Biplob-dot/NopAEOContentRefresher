//using Microsoft.AspNetCore.Mvc;
//using Nop.Core.Domain.Catalog;
//using Nop.Services.Catalog;
//using Nop.Services.Security;
//using Nop.Web.Areas.Admin.Factories;
//using Nop.Web.Areas.Admin.Models.Catalog;
//using Nop.Web.Framework;
//using Nop.Web.Framework.Controllers;
//using Nop.Web.Framework.Mvc.Filters;

//namespace Nop.Web.Areas.Admin.Controllers;

//[AuthorizeAdmin]
//[Area(AreaNames.ADMIN)]
//[AutoValidateAntiforgeryToken]
//public class FeatureController : BaseAdminController
//{
//    #region Fields

//    private readonly IFeatureService _featureService;
//    private readonly IFeatureModelFactory _featureModelFactory;
//    private readonly IPermissionService _permissionService;

//    #endregion

//    #region Constructor

//    public FeatureController(
//        IFeatureService featureService,
//        IFeatureModelFactory featureModelFactory,
//        IPermissionService permissionService)
//    {
//        _featureService = featureService;
//        _featureModelFactory = featureModelFactory;
//        _permissionService = permissionService;
//    }

//    #endregion

//    #region List

//    // GET: /Admin/Feature/List
//    public async Task<IActionResult> List()
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_VIEW))
//            return AccessDeniedView();

//        var searchModel = await _featureModelFactory
//            .PrepareFeatureSearchModelAsync(new FeatureSearchModel());

//        return View(searchModel);
//    }

//    // POST: /Admin/Feature/List — called by DataTables via AJAX
//    [HttpPost]
//    public async Task<IActionResult> List(FeatureSearchModel searchModel)
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_VIEW))
//            return await AccessDeniedDataTablesJson();

//        var listModel = await _featureModelFactory
//            .PrepareFeatureListModelAsync(searchModel);

//        return Json(listModel);
//    }

//    #endregion

//    #region Create

//    // GET: /Admin/Feature/Create
//    public async Task<IActionResult> Create()
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE))
//            return AccessDeniedView();

//        var model = await _featureModelFactory
//            .PrepareFeatureModelAsync(null, null);

//        return View(model);
//    }

//    // POST: /Admin/Feature/Create
//    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
//    public async Task<IActionResult> Create(FeatureModel model, bool continueEditing)
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE))
//            return AccessDeniedView();

//        if (ModelState.IsValid)
//        {
//            var feature = new Feature
//            {
//                Name = model.Name,
//                Description = model.Description
//            };

//            await _featureService.InsertFeatureAsync(feature);

//            NotifySuccess("Feature created successfully");

//            // "Save and continue edit" vs "Save"
//            return continueEditing
//                ? RedirectToAction("Edit", new { id = feature.Id })
//                : RedirectToAction("List");
//        }

//        // Validation failed — redisplay form with errors
//        model = await _featureModelFactory.PrepareFeatureModelAsync(model, null);

//        return View(model);
//    }

//    #endregion

//    #region Edit

//    // GET: /Admin/Feature/Edit/5
//    public async Task<IActionResult> Edit(int id)
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE))
//            return AccessDeniedView();

//        var feature = await _featureService.GetFeatureByIdAsync(id);

//        if (feature == null)
//            return RedirectToAction("List");

//        var model = await _featureModelFactory.PrepareFeatureModelAsync(null, feature);

//        return View(model);
//    }

//    // POST: /Admin/Feature/Edit/5
//    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
//    public async Task<IActionResult> Edit(FeatureModel model, bool continueEditing)
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE))
//            return AccessDeniedView();

//        var feature = await _featureService.GetFeatureByIdAsync(model.Id);

//        if (feature == null)
//            return RedirectToAction("List");

//        if (ModelState.IsValid)
//        {
//            feature.Name = model.Name;
//            feature.Description = model.Description;

//            await _featureService.UpdateFeatureAsync(feature);

//            NotifySuccess("Feature updated successfully");

//            return continueEditing
//                ? RedirectToAction("Edit", new { id = feature.Id })
//                : RedirectToAction("List");
//        }

//        // Validation failed — redisplay with errors
//        model = await _featureModelFactory.PrepareFeatureModelAsync(model, feature);

//        return View(model);
//    }

//    #endregion

//    #region Delete

//    // POST: /Admin/Feature/Delete/5
//    [HttpPost]
//    public async Task<IActionResult> Delete(int id)
//    {
//        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE))
//            return AccessDeniedView();

//        var feature = await _featureService.GetFeatureByIdAsync(id);

//        if (feature == null)
//            return RedirectToAction("List");

//        await _featureService.DeleteFeatureAsync(feature);

//        NotifySuccess("Feature deleted successfully");

//        return RedirectToAction("List");
//    }

//    #endregion
//}