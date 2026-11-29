
import { useEffect, useState } from "react";
import adminService from "../services/adminService";
import DashboardCard from "../../dashboard/components/DashboardCard";

function AdminDashboardStatistics() {
    const [statistics, setStatistics] = useState(null);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState(null);

    useEffect(() => {
        const fetchStatistics = async () => {
            try {
                const result =
                    await adminService.getDashboardStatistics();

                setStatistics(result);
            } catch (error) {
                setError(
                    error.response?.data?.message ||
                    "Failed to load dashboard statistics."
                );
            } finally {
                setIsLoading(false);
            }
        };

        fetchStatistics();
    }, []);

    if (isLoading) {
        return (
            <div className="alert alert-info">
                Loading dashboard statistics...
            </div>
        );
    }

    if (error) {
        return (
            <div className="alert alert-danger" role="alert">
                {error}
            </div>
        );
    }

    if (!statistics) {
        return null;
    }

    return (
        <section className="mb-5">
            <h2 className="mb-4">Platform Overview</h2>

            {/* Main Statistics */}
            <div className="row g-4 mb-4">
                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Total Users"
                        value={statistics.totalUsers}
                        icon="👥"
                        description={`${statistics.activeUsers} active users`}
                    />
                </div>

                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Total Donors"
                        value={statistics.totalDonors}
                        icon="🩸"
                        description="Registered donor profiles"
                    />
                </div>

                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Verified Donors"
                        value={statistics.verifiedDonors}
                        icon="✅"
                        description="Approved donor profiles"
                    />
                </div>

                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Pending Donors"
                        value={statistics.pendingDonors}
                        icon="⏳"
                        description="Awaiting verification"
                    />
                </div>
            </div>

            {/* Additional Statistics */}
            <div className="row g-4 mb-4">
                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Rejected Donors"
                        value={statistics.rejectedDonors}
                        icon="❌"
                        description="Rejected registrations"
                    />
                </div>

                <div className="col-12 col-md-6 col-xl-3">
                    <DashboardCard
                        title="Total Blood Requests"
                        value={statistics.totalBloodRequests}
                        icon="📋"
                        description="All registered requests"
                    />
                </div>
            </div>

            {/* Blood Request Status Overview */}
            <div className="card shadow-sm border-0">
                <div className="card-body">
                    <h5 className="fw-bold mb-4">
                        Blood Request Overview
                    </h5>

                    <div className="row g-3">
                        <div className="col-6 col-md-3">
                            <h3 className="text-primary">
                                {statistics.openBloodRequests}
                            </h3>
                            <span className="text-muted">
                                Open
                            </span>
                        </div>

                        <div className="col-6 col-md-3">
                            <h3 className="text-warning">
                                {statistics.partiallyFulfilledRequests}
                            </h3>
                            <span className="text-muted">
                                Partially Fulfilled
                            </span>
                        </div>

                        <div className="col-6 col-md-3">
                            <h3 className="text-success">
                                {statistics.fulfilledRequests}
                            </h3>
                            <span className="text-muted">
                                Fulfilled
                            </span>
                        </div>

                        <div className="col-6 col-md-3">
                            <h3 className="text-danger">
                                {statistics.cancelledRequests}
                            </h3>
                            <span className="text-muted">
                                Cancelled
                            </span>
                        </div>
                    </div>
                </div>
            </div>
        </section>
    );
}

export default AdminDashboardStatistics;
