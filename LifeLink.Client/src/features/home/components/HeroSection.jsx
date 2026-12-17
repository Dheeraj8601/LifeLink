import { Link } from 'react-router-dom'
import { useAuth } from '../../authentication/context/AuthContext'

function HeroSection() {
  const { isAuthenticated, isLoading } = useAuth()

  return (
    <section className="text-center py-5">
      <h1 className="display-4 fw-bold">
        Every Drop Can <span className="text-danger">Save a Life</span>
      </h1>

      <p className="lead text-secondary mt-3">
        Connect blood donors with people in need. Together, we can make
        emergency blood donation faster and easier.
      </p>

      {!isLoading && !isAuthenticated && (
        <div className="mt-4">
          <Link to="/register" className="btn btn-danger btn-lg me-3">
            Find Blood Donors
          </Link>

          <Link to="/register" className="btn btn-outline-danger btn-lg">
            Become a Donor
          </Link>
        </div>
      )}
    </section>
  )
}

export default HeroSection
