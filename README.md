# Digital Queue and Smart Token Management

Digital Queue manages appointments and walk-in-style queue tickets for **one hospital per deployment**. A customer books a service, follows a token in the browser and sees which counter to visit when called. The same token represents both the booking and its place in the queue.

## Flow

1. **Admin sets up the hospital.** The admin sets opening hours, holidays and how far ahead customers can book. Each service has its own token prefix, daily limit, average duration, hours and breaks. The admin creates counters and assigns staff.
2. **Customer chooses a service and date.** A shared ticket works at any eligible counter. For a named appointment, the customer chooses a counter and a preferred arrival time. That time does not give priority or guarantee when service starts.
3. **The customer receives a token.** The system checks availability and duplicate bookings. If the booking fits the schedule, it issues the next token number for that service and date. Future bookings enter the waiting queue on the booked date.
4. **Customer tracks the queue.** The ticket updates automatically to show the current status, tokens being served, people ahead, queue position and estimated wait.
5. **Staff call the next customer.** At an open, online and available counter, staff call the lowest-numbered waiting token eligible for that counter. The customer sees which counter to visit.
6. **Staff finish the visit.** Staff start and complete service, or skip a called token with a reason. The counter becomes available for the next customer. Staff and admins can review daily activity within their permissions.

### Ticket lifecycle

```mermaid
stateDiagram-v2
    [*] --> Booked : Future date
    [*] --> Waiting : Today
    Booked --> Waiting : Activated on booking date
    Booked --> Cancelled
    Waiting --> Cancelled
    Waiting --> Called : Call next
    Called --> InService : Start
    Called --> Skipped : Skip with reason
    InService --> Completed : Finish
```

A called ticket occupies its counter until completion or skipping. Cancellation frees booking capacity but never reuses the issued number.

### How position and wait time differ

**Position** is one plus the number of earlier eligible waiting tickets. For example, if GEN010 is in service, GEN011 was cancelled and GEN012 and GEN013 are waiting in the same shared queue, GEN013 is **second**, with **one person ahead**. GEN010 affects the wait but is no longer waiting.

**Estimated wait** accounts for the work remaining at each online counter, earlier tickets, reservations, breaks and closing time. The estimate uses the configured service duration until enough completed visits are available to calculate a recent average. If no eligible counter can fit the service today, the estimate is unavailable rather than zero.
