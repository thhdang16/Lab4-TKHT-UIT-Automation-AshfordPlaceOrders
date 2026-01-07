using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;

namespace AshfordAutomation
{
    class Program
    {
        static void Main(string[] args)
        {
            // 1. Cấu hình Chrome Options
            ChromeOptions options = new ChromeOptions();
            options.AddArgument("--start-maximized");
            options.AddExcludedArgument("enable-automation");
            options.AddAdditionalOption("useAutomationExtension", false);

            // 2. Khởi tạo WebDriver
            IWebDriver driver = new ChromeDriver(options);

            try
            {
                // 3. Điều hướng
                string url = "https://www.ashford.com/";
                Console.WriteLine("Dang truy cap vao: " + url);
                driver.Navigate().GoToUrl(url);

                // 4. Đợi trang tải
                Thread.Sleep(500);
                Console.WriteLine("Tieu de trang: " + driver.Title);
                Thread.Sleep(500);

                // --- XỬ LÝ POPUP QUẢNG CÁO ---
                try
                {
                    WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

                    IWebElement noThanksBtn = wait.Until(ExpectedConditions.ElementToBeClickable(By.XPath("//*[contains(text(), 'No, thanks')]")));
                    noThanksBtn.Click();
                    Console.WriteLine("Da dong Popup bang nut 'No, thanks'.");
                }
                catch (Exception)
                {
                    Console.WriteLine("Khong tim thay nut 'No, thanks'.");                   
                }

                // --- KHỞI TẠO DANH SÁCH ĐƠN HÀNG ---
                var orders = new List<(string SKU, int Quantity)>
                {
                    ("12110B", 2),
                    ("DIETRICH-OT-3", 1),
                    ("AI6057-SSL2F-330-A", 1),
                    ("GL0379", 1),
                    ("DIETRICH-OT-2", 1),
                    ("2100018", 1),
                    ("121131B", 1),
                    ("0607292", 1),
                    ("SFYN01522", 1),
                    ("GL0376", 1)
                };

                WebDriverWait waitOrder = new WebDriverWait(driver, TimeSpan.FromSeconds(15));

                // --- BẮT ĐẦU VÒNG LẶP ---
                foreach (var order in orders)
                {
                    Console.WriteLine($"\n--- Dang xu ly SKU: {order.SKU} ---");

                    try
                    {
                        // 1. TRUY CẬP LINK TÌM KIẾM
                        string searchUrl = $"https://www.ashford.com/search?q={order.SKU}&type=product";
                        driver.Navigate().GoToUrl(searchUrl);

                        // Đợi trang load và xem nó có tự redirect không
                        Thread.Sleep(1000);

                        // 2. KIỂM TRA CHÍNH XÁC VỊ TRÍ (Dựa vào URL)
                        string currentUrl = driver.Url.ToLower();
                        Console.WriteLine($"-> URL hien tai: {currentUrl}");
                        // Nếu URL vẫn chứa chữ "search", nghĩa là chưa vào được sản phẩm
                        if (currentUrl.Contains("/search"))
                        {
                            Console.WriteLine("-> Phat hien dang o trang Tim Kiem. Can click vao san pham...");

                            try
                            {
                                // TÌM VÀ CLICK SẢN PHẨM

                                // 1. XPath: lấy sản phẩm đầu tiên [1]
                                string targetXPath = "(//a[contains(@class, 'full-unstyled-link')])[1]";

                                IWebElement productLink = waitOrder.Until(ExpectedConditions.ElementExists(By.XPath(targetXPath)));

                                Console.WriteLine("-> Tim thay Link san pham: " + productLink.Text);

                                // 2. Scroll (Cuộn) xuống chỗ đó cho chắc ăn
                                IJavaScriptExecutor js = (IJavaScriptExecutor)driver;
                                js.ExecuteScript("arguments[0].scrollIntoView({behavior: 'smooth', block: 'center'});", productLink);
                                Thread.Sleep(1000);

                                //// 3. Click bằng Javascript (Bất chấp mọi vật cản)
                                js.ExecuteScript("arguments[0].click();", productLink);

                                Console.WriteLine("-> Da Click (JS). Dang doi chuyen trang...");
                                Thread.Sleep(2000);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"[LOI CLICK SAN PHAM]: Khong click duoc. Ly do: {ex.Message}");
                            }
                        }
                        else if (currentUrl.Contains("/products/"))
                        {
                            Console.WriteLine("-> Web da tu dong chuyen thang vao trang chi tiet (Tot!)");
                        }

                        // 3.TRANG CHI TIẾT
                        if (driver.Url.ToLower().Contains("/products/"))
                        {
                            try
                            {
                                Console.WriteLine("-> Bat dau them vao gio...");

                                // BƯỚC A: CLICK ADD TO CART (BUY NOW -> ADD TO CART)
                                IWebElement addToCartBtn = waitOrder.Until(ExpectedConditions.ElementToBeClickable(By.XPath("//button[@name='add' or @type='submit' and contains(@class, 'add')]")));
                                addToCartBtn.Click();
                                Console.WriteLine("-> Da Click Add to Cart. Dang doi gio hang hien ra...");

                                // BƯỚC B: ĐỢI GIỎ HÀNG HIỆN RA & CẬP NHẬT SỐ LƯỢNG
                                try
                                {
                                    IWebElement cartQtyInput = waitOrder.Until(ExpectedConditions.ElementIsVisible(By.Name("updates[]")));

                                    Console.WriteLine("-> Gio hang da hien. Dang cap nhat so luong...");

                                    // 2. LOGIC KIỂM TRA SỐ LƯỢNG
                                    if (order.Quantity > 1)
                                    {
                                        Console.WriteLine($"-> So luong yeu cau la {order.Quantity} (> 1). Tien hanh cap nhat...");

                                        // Xóa số cũ
                                        cartQtyInput.SendKeys(Keys.Control + "a");
                                        cartQtyInput.SendKeys(Keys.Delete);

                                        // Nhập số mới
                                        cartQtyInput.SendKeys(order.Quantity.ToString());

                                        // Nhấn ENTER để Web tính lại tiền
                                        cartQtyInput.SendKeys(Keys.Enter);

                                        Console.WriteLine($"-> Da cap nhat so luong thanh: {order.Quantity}");

                                        // Đợi web loading lại giá tiền (Chỉ đợi khi có sửa đổi)
                                        Thread.Sleep(500);
                                    }
                                    else
                                    {
                                        Console.WriteLine("-> So luong la 1 (Mac dinh). Bo qua buoc nhap lieu de tiet kiem thoi gian.");
                                    }

                                    // Đợi 1 chút cho web cập nhật giá tiền xong
                                    Thread.Sleep(1000);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"[LOI CAP NHAT GIO HANG]: Khong tim thay o nhap so luong trong Drawer. {ex.Message}");
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"[LOI MUA HANG]: {ex.Message}");
                            }
                        }
                        else
                        {
                            Console.WriteLine("[CANH BAO] Van chua vao duoc trang san pham. Kiem tra lai SKU.");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[LOI TONG]: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Co loi xay ra o vong ngoai: " + ex.Message);
            }
            finally
            {
                Console.WriteLine("Ket thuc quy trinh.");
                Console.ReadLine();
            }
        }
    }
}