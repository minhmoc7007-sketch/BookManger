using BookManager.Data;
using BookManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookManager.Controllers
{
	public class BookController : Controller
	{
		private readonly AppDbContext _context;
		private readonly IWebHostEnvironment _env;

		public BookController(AppDbContext context, IWebHostEnvironment env)
		{
			_context = context;
			_env = env;
		}

		public async Task<IActionResult> Index(string? searchName, int? categoryId, decimal? minPriced, decimal? maxPriced)
		{
            ViewBag.Categories = new SelectList(
				await _context.Categories.ToListAsync(), "Id", "Name"
			);
			ViewBag.SearchName = searchName;
			ViewBag.CategoryId = categoryId;
			ViewBag.MinPriced = minPriced;
			ViewBag.MaxPriced = maxPriced;

			var books = _context.Books
				.Include(b => b.Category)
				.AsQueryable();

		    if(!string.IsNullOrEmpty(searchName))
			{
				books = books.Where(b => b.Title.Contains(searchName));
			}

			if(categoryId.HasValue)
			{
				books = books.Where(b => b.CategoryId == categoryId.Value);
			}

			if(minPriced.HasValue)
			{
				books = books.Where(b => b.Price >= minPriced.Value);
			}

			if(maxPriced.HasValue)
			{
				books = books.Where(b => b.Price <= maxPriced.Value);
			}
			return View(await books.ToListAsync());

		}

		// GET: /Book
		public async Task<IActionResult> Index()
		{
			var books = await _context.Books
				.Include(b => b.Category)
				.ToListAsync();
			return View(books);
		}

		// GET: /Book/Create
		public async Task<IActionResult> Create()
		{
			ViewBag.Categories = new SelectList(
				await _context.Categories.ToListAsync(), "Id", "Name"
			);
			return View();
		}

		// POST: /Book/Create
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(Book book, IFormFile? imageFile)
		{
			ModelState.Remove("Category");
			ModelState.Remove("ImageUrl");

			if (ModelState.IsValid)
			{
				// Xử lý upload ảnh
				if (imageFile != null && imageFile.Length > 0)
				{
					// Tạo tên file unique tránh trùng
					var fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);

					// Đường dẫn lưu file
					var savePath = Path.Combine(_env.WebRootPath, "images", fileName);

					// Lưu file vào wwwroot/images/
					using (var stream = new FileStream(savePath, FileMode.Create))
					{
						await imageFile.CopyToAsync(stream);
					}

					// Lưu đường dẫn vào DB
					book.ImageUrl = "/images/" + fileName;
				}

				book.CreatedAt = DateTime.Now;
				_context.Books.Add(book);
				await _context.SaveChangesAsync();
				return RedirectToAction(nameof(Index));
			}

			ViewBag.Categories = new SelectList(
				await _context.Categories.ToListAsync(), "Id", "Name"
			);
			return View(book);
		}

		// GET: /Book/Edit/5
		public async Task<IActionResult> Edit(int id)
		{
			var book = await _context.Books.FindAsync(id);
			if (book == null) return NotFound();

			ViewBag.Categories = new SelectList(
				await _context.Categories.ToListAsync(), "Id", "Name", book.CategoryId
			);
			return View(book);
		}

		// POST: /Book/Edit/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(int id, Book book, IFormFile? imageFile)
		{
			if (id != book.Id) return NotFound();

			ModelState.Remove("Category");
			ModelState.Remove("ImageUrl");

			if (ModelState.IsValid)
			{
				var existingBook = await _context.Books
					.AsNoTracking()
					.FirstOrDefaultAsync(b => b.Id == id);

				book.CreatedAt = existingBook!.CreatedAt;

				// Xử lý upload ảnh mới
				if (imageFile != null && imageFile.Length > 0)
				{
					// Xóa ảnh cũ nếu có
					if (!string.IsNullOrEmpty(existingBook.ImageUrl))
					{
						var oldPath = Path.Combine(_env.WebRootPath, existingBook.ImageUrl.TrimStart('/'));
						if (System.IO.File.Exists(oldPath))
							System.IO.File.Delete(oldPath);
					}

					// Lưu ảnh mới
					var fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
					var savePath = Path.Combine(_env.WebRootPath, "images", fileName);
					using (var stream = new FileStream(savePath, FileMode.Create))
					{
						await imageFile.CopyToAsync(stream);
					}
					book.ImageUrl = "/images/" + fileName;
				}
				else
				{
					// Không upload ảnh mới → giữ ảnh cũ
					book.ImageUrl = existingBook.ImageUrl;
				}

				_context.Update(book);
				await _context.SaveChangesAsync();
				return RedirectToAction(nameof(Index));
			}

			ViewBag.Categories = new SelectList(
				await _context.Categories.ToListAsync(), "Id", "Name", book.CategoryId
			);
			return View(book);
		}

		// GET: /Book/Delete/5
		public async Task<IActionResult> Delete(int id)
		{
			var book = await _context.Books
				.Include(b => b.Category)
				.FirstOrDefaultAsync(b => b.Id == id);
			if (book == null) return NotFound();
			return View(book);
		}

		// POST: /Book/Delete/5
		[HttpPost, ActionName("Delete")]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteConfirmed(int id)
		{
			var book = await _context.Books.FindAsync(id);
			if (book != null)
			{
				// Xóa ảnh khi xóa sách
				if (!string.IsNullOrEmpty(book.ImageUrl))
				{
					var imagePath = Path.Combine(_env.WebRootPath, book.ImageUrl.TrimStart('/'));
					if (System.IO.File.Exists(imagePath))
						System.IO.File.Delete(imagePath);
				}

				_context.Books.Remove(book);
				await _context.SaveChangesAsync();
			}
			return RedirectToAction(nameof(Index));
		}
	}
}