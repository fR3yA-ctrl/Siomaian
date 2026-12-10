
using System;
using System.Collections.Generic;

namespace Siomaian.Core;

public class CustomerQueue
{
    public const int MaximumCustomers = 3;

    private readonly List<Customer> _customers
        = new();

    private readonly DayManager _dayManager;
    private readonly Stall _stall;

    public IReadOnlyList<Customer> Customers =>
        _customers.AsReadOnly();

    public int Count => _customers.Count;

    public bool IsFull =>
        Count >= MaximumCustomers;

    public CustomerQueue(
        DayManager dayManager,
        Stall stall)
    {
        _dayManager = dayManager;
        _stall = stall;
    }

    public bool TryAddCustomer(Customer customer)
    {
        if (!_dayManager.CanAcceptCustomers ||
            IsFull ||
            _customers.Contains(customer) ||
            customer.State != CustomerState.Arrived)
        {
            return false;
        }

        _customers.Add(customer);

        return true;
    }

    public bool TakeOrder(Customer customer)
    {
        if (!_dayManager.CanAcceptCustomers ||
            !_customers.Contains(customer))
        {
            return false;
        }

        return customer.TakeOrder();
    }

    public void Update(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime));

        if (_dayManager.IsGameOver)
        {
            _customers.Clear();
            return;
        }

        if (!_dayManager.CanServeCustomers)
            return;

        float serviceTime = _dayManager.TimeRemaining;

        for (int i = _customers.Count - 1; i >= 0; i--)
        {
            Customer customer = _customers[i];

            // Customer is waiting to place an order.
            if (customer.IsWaitingToOrder)
            {
                // Closing takes priority over order-wait timeout.
                if (serviceTime <= deltaTime &&
                    serviceTime <= customer.RemainingOrderWait)
                {
                    customer.LeaveWithoutOrdering();

                    _customers.RemoveAt(i);
                }
                else if (customer.UpdateOrderWait(
                    Math.Min(deltaTime, serviceTime)))
                {
                    _customers.RemoveAt(i);

                    _dayManager.ChangeReputation(-3);
                }
            }

            // Customer has ordered and is waiting for food.
            else if (customer.IsWaiting)
            {
                if (customer.Update(deltaTime))
                {
                    _customers.RemoveAt(i);

                    _dayManager.ChangeReputation(-5);
                }
            }

            if (_dayManager.IsGameOver)
            {
                _customers.Clear();
                break;
            }
        }
    }


    public ServiceResult? ServeCustomer(
        Customer customer,
        Plate plate)
    {
        if (!_dayManager.CanServeCustomers ||
            !_customers.Contains(customer) ||
            !customer.IsWaiting ||
            plate.IsServed ||
            plate.SiomaiCount == 0)
        {
            return null;
        }

        ServiceResult result =
            customer.ReactToOrder(plate);

        plate.MarkServed();

        customer.MarkServed();

        _customers.Remove(customer);

        // RecordSale is the only place money goes into the wallet.
        _dayManager.RecordSale(
            result.Payment,
            result.Tip);

        _dayManager.ChangeReputation(
            result.ReputationChange);

        if (_dayManager.IsGameOver)
            _customers.Clear();

        return result;
    }
}
