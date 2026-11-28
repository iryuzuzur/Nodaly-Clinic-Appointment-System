using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    public class NodalyController : Controller
    {
        // GET: NodalyController
        public ActionResult SignInView()
        {
            return View();
        }

        // GET: NodalyController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: NodalyController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: NodalyController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: NodalyController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: NodalyController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: NodalyController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: NodalyController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
