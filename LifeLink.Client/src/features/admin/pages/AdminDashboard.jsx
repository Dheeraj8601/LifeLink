
import Navbar from "../../../components/layout/Navbar";
import Footer from "../../../components/layout/Footer";
import PendingDonors from "../components/PendingDonors";
import AdminDashboardStatistics from "../components/AdminDashboardStatistics";
import CityManagement from "../components/CityManagement";

function AdminDashboard() {
    return (
        <>
            <Navbar />

            <main className="container py-5">
                <div className="mb-4">
                    <h1>Admin Dashboard</h1>
                    <p className="text-muted">
                        Manage donor registrations, verification,
                        platform statistics, and available cities.
                    </p>
                </div>

                {/* Platform Statistics */}
                <AdminDashboardStatistics />

                {/* City Management */}
                <CityManagement />

                {/* Donor Management */}
                <PendingDonors />
            </main>

            <Footer />
        </>
    );
}

export default AdminDashboard;
