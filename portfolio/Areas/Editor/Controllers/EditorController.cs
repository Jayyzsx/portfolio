using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace portfolio.Areas.Editor.Controllers;

// Every editor controller inherits from this one. [Authorize] means: signed-out visitors are
// sent to the login page, for EVERY action of EVERY editor controller.
[Area("Editor")]
[Authorize]
public abstract class EditorController : Controller
{
}
