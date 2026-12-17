using System;
using System.Collections.Generic;

namespace ChudoObyv.Models;

public partial class Subcategory
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string SubcategoryName { get; set; } = null!;

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
