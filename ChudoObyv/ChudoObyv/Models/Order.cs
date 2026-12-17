using System;
using System.Collections.Generic;

namespace ChudoObyv.Models;

public partial class Order
{
    public int Id { get; set; }

    public DateOnly OrderDate { get; set; }

    public int ClientUserId { get; set; }

    public virtual User ClientUser { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
