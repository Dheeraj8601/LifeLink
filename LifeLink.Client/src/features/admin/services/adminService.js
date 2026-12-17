
import apiClient from "../../../core/api/apiClient";

const adminService = {
    getDashboardStatistics: async () => {
        const response = await apiClient.get(
            "/admin/dashboard/statistics"
        );
        return response.data;
    },

    getPendingDonors: async () => {
        const response = await apiClient.get("/admin/donors/pending");
        return response.data;
    },
    getReviewedDonors: async (status, pageNumber, signal) => {
        const response = await apiClient.get("/admin/donors/reviewed", {
            params: { status, pageNumber },
            signal,
        });
        return response.data;
    },

    verifyDonor: async (donorId) => {
        const response = await apiClient.put(
            `/admin/donors/${donorId}/verify`
        );
        return response.data;
    },

    rejectDonor: async (donorId, rejectionReason) => {
        const response = await apiClient.put(
            `/admin/donors/${donorId}/reject`,
            { rejectionReason }
        );
        return response.data;
    }
};

export default adminService;
