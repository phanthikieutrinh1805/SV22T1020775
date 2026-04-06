using SV22T1020775.Models.Sales;
namespace SV22T1020775.Admin.AppCodes
{
    /// <summary>
    /// Cung cac chuc nang xu ly tren gio hang  
    /// </summary>
    public class ShoppingCartService
    {
       private const string CART = "Cart";
    
        /// <summary>
        /// Lấy giỏ hàng từ session
        /// </summary>
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if(cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
            }
            return cart;
        }


        /// <summary>
        /// Lấy thông tin một giỏ hàng
        /// </summary>
        public static OrderDetailViewInfo? GetCartItem(int productID)
        {
            var cart = GetShoppingCart();
            return cart.FirstOrDefault(x => x.ProductID == productID);
        }



        //Thêm mặt hàng vào giỏ
        public static void AddItemToCart(OrderDetailViewInfo item)
   {
    var cart = GetShoppingCart();
    var existingItem = cart.FirstOrDefault(x => x.ProductID == item.ProductID);
    if(existingItem == null)
    {
        cart.Add(item);
    }
    else
    {
        existingItem.Quantity += item.Quantity;
        existingItem.SalePrice = item.SalePrice;
    }
    ApplicationContext.SetSessionData(CART, cart);
   }
        

        /// <summary>
        /// Cập nhật số lượng và gia cua mot mat hang them vao gio
        /// </summary>
        public static void UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var existingItem = cart.FirstOrDefault(x => x.ProductID == productID);
            if(existingItem != null)
            {
                existingItem.Quantity = quantity;
                existingItem.SalePrice = salePrice;
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// <summary>
        /// Xóa mặt hàng ra khỏi giỏ
        /// </summary>
        public static void RemoveCartItem(int productID)
        {
            var cart = GetShoppingCart();
            int index= cart.FindIndex(x => x.ProductID == productID);
            ApplicationContext.SetSessionData(CART, cart);
            if(index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// <summary>
        /// Xóa toàn bộ mặt hàng ra khỏi giỏ
        /// </summary>
        public static void ClearCart()
        {
            var cart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(CART, cart);
        }
        
    }
}
