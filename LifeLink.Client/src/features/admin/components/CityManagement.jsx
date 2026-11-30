
import { useEffect, useState } from "react";
import cityService from "../../../core/services/cityService";
import "./CityManagement.css";

function CityManagement() {
    const [cities, setCities] = useState([]);
    const [name, setName] = useState("");
    const [state, setState] = useState("");

    const [loading, setLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);

    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    const loadCities = async () => {
        try {
            setLoading(true);
            setError("");

            const data = await cityService.getAllCities();
            setCities(Array.isArray(data) ? data : []);
        } catch (err) {
            setError(
                err.response?.data?.message ||
                "Unable to load cities. Please try again."
            );
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadCities();
    }, []);

    const handleSubmit = async (e) => {
        e.preventDefault();

        setError("");
        setSuccess("");

        const cityName = name.trim();
        const stateName = state.trim();

        if (cityName.length < 2 || stateName.length < 2) {
            setError("City and state names must contain at least 2 characters.");
            return;
        }

        try {
            setSubmitting(true);

            const response = await cityService.createCity({
                name: cityName,
                state: stateName,
            });

            setSuccess(
                response.message || "City created successfully."
            );

            setName("");
            setState("");

            await loadCities();
        } catch (err) {
            if (err.response?.status === 409) {
                setError(
                    err.response.data?.message ||
                    "This city already exists in the selected state."
                );
            } else {
                setError(
                    err.response?.data?.message ||
                    "Unable to create city. Please try again."
                );
            }
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <section className="card shadow-sm mb-4">
            <div className="card-body p-4">
                <div className="d-flex justify-content-between align-items-center mb-3">
                    <div>
                        <h4 className="mb-1">City Management</h4>
                        <p className="text-muted mb-0">
                            Add and manage cities available on LifeLink.
                        </p>
                    </div>

                    <button
                        type="button"
                        className="btn btn-outline-primary btn-sm"
                        onClick={loadCities}
                        disabled={loading}
                    >
                        {loading ? "Refreshing..." : "Refresh"}
                    </button>
                </div>

                {error && (
                    <div className="alert alert-danger" role="alert">
                        {error}
                    </div>
                )}

                {success && (
                    <div className="alert alert-success" role="alert">
                        {success}
                    </div>
                )}

                <form onSubmit={handleSubmit} className="city-form mb-4">
                    <div className="row g-3 align-items-end">
                        <div className="col-md-5">
                            <label
                                htmlFor="cityName"
                                className="form-label"
                            >
                                City Name
                            </label>

                            <input
                                id="cityName"
                                type="text"
                                className="form-control"
                                placeholder="Enter city name"
                                value={name}
                                onChange={(e) => setName(e.target.value)}
                                maxLength={100}
                                required
                            />
                        </div>

                        <div className="col-md-5">
                            <label
                                htmlFor="cityState"
                                className="form-label"
                            >
                                State
                            </label>

                            <input
                                id="cityState"
                                type="text"
                                className="form-control"
                                placeholder="Enter state name"
                                value={state}
                                onChange={(e) => setState(e.target.value)}
                                maxLength={100}
                                required
                            />
                        </div>

                        <div className="col-md-2">
                            <button
                                type="submit"
                                className="btn btn-primary w-100"
                                disabled={submitting}
                            >
                                {submitting ? "Adding..." : "Add City"}
                            </button>
                        </div>
                    </div>
                </form>

                <hr />

                <div className="d-flex justify-content-between align-items-center mb-3">
                    <h5 className="mb-0">Available Cities</h5>
                    <span className="badge bg-primary">
                        {cities.length} Cities
                    </span>
                </div>

                {loading ? (
                    <p className="text-muted mb-0">Loading cities...</p>
                ) : cities.length === 0 ? (
                    <p className="text-muted mb-0">
                        No cities found.
                    </p>
                ) : (
                    <div className="table-responsive">
                        <table className="table table-hover align-middle">
                            <thead className="table-light">
                                <tr>
                                    <th style={{ width: "80px" }}>#</th>
                                    <th>City</th>
                                    <th>State</th>
                                </tr>
                            </thead>

                            <tbody>
                                {cities.map((city, index) => (
                                    <tr key={city.id}>
                                        <td>{index + 1}</td>
                                        <td className="fw-semibold">
                                            {city.name}
                                        </td>
                                        <td>{city.state}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>
        </section>
    );
}

export default CityManagement;
