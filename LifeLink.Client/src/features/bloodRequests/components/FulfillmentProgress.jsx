import './FulfillmentProgress.css'

function FulfillmentProgress({
    confirmedUnits = 0,
    unitsRequired = 0,
}) {
    const required = Math.max(0, Number(unitsRequired) || 0)
    const confirmed = Math.max(0, Number(confirmedUnits) || 0)

    const percentage = required > 0
        ? Math.min((confirmed / required) * 100, 100)
        : 0

    const isFulfilled = required > 0 && confirmed >= required

    return (
        <div className="fulfillment-progress mt-3">
            <div className="d-flex justify-content-between align-items-center mb-2">
                <strong>Donation Progress</strong>

                <span className="fw-semibold">
                    {confirmed} / {required} units
                </span>
            </div>

            <div
                className="progress"
                role="progressbar"
                aria-label="Confirmed donation progress"
                aria-valuenow={percentage}
                aria-valuemin="0"
                aria-valuemax="100"
            >
                <div
                    className={`progress-bar ${
                        isFulfilled ? 'bg-success' : 'bg-danger'
                    }`}
                    style={{ width: `${percentage}%` }}
                />
            </div>

            <div className="d-flex justify-content-between mt-2">
                <small className="text-muted">
                    {Math.max(required - confirmed, 0)} units remaining
                </small>

                {isFulfilled && (
                    <small className="text-success fw-semibold">
                        Requirement fulfilled
                    </small>
                )}
            </div>
        </div>
    )
}

export default FulfillmentProgress