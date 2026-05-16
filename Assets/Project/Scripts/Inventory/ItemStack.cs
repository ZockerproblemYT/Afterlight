[System.Serializable]
public class ItemStack
{
    public Item item;
    public int amount;

    public ItemStack(Item item, int amount)
    {
        this.item = item;
        this.amount = amount;
    }

    public override bool Equals(object obj)
    {
        if (obj is not ItemStack other)
            return false;

        return item == other.item && amount == other.amount;
    }

    public override int GetHashCode()
    {
        return (item?.GetHashCode() ?? 0) ^ amount;
    }
}
