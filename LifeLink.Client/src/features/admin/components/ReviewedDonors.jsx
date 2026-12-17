import { useEffect, useState } from "react";
import adminService from "../services/adminService";
import "./PendingDonors.css";

const statuses = ["Accepted", "Rejected"];

function ReviewedDonors() {
    const [request, setRequest] = useState({ status: "Accepted", pageNumber: 1 });
    const [result, setResult] = useState(null);
    const { status, pageNumber } = request;
    const currentResult = result?.request === request ? result : null;
    const page = currentResult?.page;

    useEffect(() => {
        const controller = new AbortController();

        async function loadReviewedDonors() {
            try {
                const page = await adminService.getReviewedDonors(
                    status, pageNumber, controller.signal
                );
                if (!controller.signal.aborted) {
                    setResult({ request, page });
                }
            } catch {
                if (!controller.signal.aborted) {
                    setResult({ request, error: "Failed to load reviewed donors." });
                }
            }
        }

        // Strict Mode can clean up this effect before it should send a request.
        queueMicrotask(() => {
            if (!controller.signal.aborted) {
                loadReviewedDonors();
            }
        });
        return () => controller.abort();
    }, [request, status, pageNumber]);

    return (
        <section id="reviewed-donors" className="admin-pending-donors" aria-labelledby="reviewed-donors-title">
            <div className="admin-pending-header">
                <h2 id="reviewed-donors-title">Reviewed Donors</h2>
                <button
                    type="button"
                    className="admin-refresh-button"
                    onClick={() => setRequest({ ...request, pageNumber: 1 })}
                >
                    Refresh
                </button>
            </div>

            <div className="btn-group mb-3" role="group" aria-label="Review status">
                {statuses.map((reviewStatus) => (
                    <button
                        key={reviewStatus}
                        type="button"
                        className={status === reviewStatus ? "btn btn-danger" : "btn btn-outline-danger"}
                        aria-pressed={status === reviewStatus}
                        onClick={() => {
                            if (status !== reviewStatus) {
                                setRequest({ status: reviewStatus, pageNumber: 1 });
                            }
                        }}
                    >
                        {reviewStatus}
                    </button>
                ))}
            </div>

            {!currentResult && (
                <p className="admin-pending-loading" role="status">Loading reviewed donors...</p>
            )}

            {currentResult?.error && (
                <p className="admin-error-message" role="alert">{currentResult.error}</p>
            )}

            {page?.items.length === 0 && (
                <div className="admin-empty-state" role="status">
                    {page.totalCount === 0
                        ? `No ${status.toLowerCase()} donors found.`
                        : "No donors on this page."}
                </div>
            )}

            {page?.items.length > 0 && (
                <div className="table-responsive">
                    <table className="table table-striped align-middle">
                        <caption className="visually-hidden">{status} donors</caption>
                        <thead>
                            <tr>
                                <th scope="col">Name</th>
                                <th scope="col">Blood Group</th>
                                <th scope="col">Place</th>
                                <th scope="col">Status</th>
                            </tr>
                        </thead>
                        <tbody>
                            {page.items.map((donor, index) => (
                                <tr key={index}>
                                    <td>{donor.name}</td>
                                    <td>{donor.bloodGroup}</td>
                                    <td>{donor.place}</td>
                                    <td>{donor.status}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}

            {page && (page.hasPreviousPage || page.hasNextPage) && (
                <nav className="d-flex align-items-center gap-3" aria-label="Reviewed donors pages">
                    <button
                        type="button"
                        className="btn btn-outline-secondary"
                        disabled={!page.hasPreviousPage}
                        onClick={() => setRequest({ status, pageNumber: pageNumber - 1 })}
                    >
                        Previous
                    </button>
                    <span>Page {pageNumber}{pageNumber <= page.totalPages && ` of ${page.totalPages}`}</span>
                    <button
                        type="button"
                        className="btn btn-outline-secondary"
                        disabled={!page.hasNextPage}
                        onClick={() => setRequest({ status, pageNumber: pageNumber + 1 })}
                    >
                        Next
                    </button>
                </nav>
            )}
        </section>
    );
}

export default ReviewedDonors;
